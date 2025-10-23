using Amazon.Auth.AccessControlPolicy;
using Amazon.Auth.AccessControlPolicy.ActionIdentifiers;
using Amazon.S3;
using Amazon.S3.Model;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Processing;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using static Amazon.Auth.AccessControlPolicy.Statement;

namespace HumHum.Backend.Services
{
    public class AwsStorageService : IStorageService
    {
        private readonly IAmazonS3 client;
        private readonly StorageConfiguration configuration;
        private readonly ILogger<AwsStorageService> logger;

        public AwsStorageService(IOptions<StorageConfiguration> configuration, ILogger<AwsStorageService> logger)
        {
            this.configuration = configuration.Value;
            this.logger = logger;

            var config = new AmazonS3Config() { ServiceURL = this.configuration.ServiceEndPoint, ForcePathStyle = true };
            client = new AmazonS3Client(awsAccessKeyId: this.configuration.AccountKey, awsSecretAccessKey: this.configuration.AccountSecret, clientConfig: config);
        }

        public async Task InitializeContainersAsync()
        {
            var request = new PutBucketRequest()
            {
                BucketName = configuration.AdminsContainer,
                CannedACL = S3CannedACL.PublicRead,
            };

            await CreateContainerIfNotExists(request);

            request.BucketName = configuration.EmployeesContainer;

            await CreateContainerIfNotExists(request);

            request.BucketName = configuration.CaptainsContainer;

            await CreateContainerIfNotExists(request);

            request.BucketName = configuration.CaptainsDocumentsContainer;

            await CreateContainerIfNotExists(request);

            request.BucketName = configuration.ClientsContainer;

            await CreateContainerIfNotExists(request);

            request.BucketName = configuration.StoresContainer;

            await CreateContainerIfNotExists(request);

            request.BucketName = configuration.ProductsContainer;

            await CreateContainerIfNotExists(request);

            request.BucketName = configuration.MenusContainer;

            await CreateContainerIfNotExists(request);

            request.BucketName = configuration.AdvertisementsContainer;

            await CreateContainerIfNotExists(request);

            request.BucketName = configuration.OrdersContainer;

            await CreateContainerIfNotExists(request);

            request.BucketName = configuration.SupportChatContainer;

            await CreateContainerIfNotExists(request);

            request.BucketName = configuration.StaticFilesContainer;

            await CreateContainerIfNotExists(request);
        }

        private async Task CreateContainerIfNotExists(PutBucketRequest request)
        {
            try
            {
                if (!await client.DoesS3BucketExistAsync(bucketName: request.BucketName))
                    await client.PutBucketAsync(request);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.CreateStorageContainer, ex, "Unable to create storage container");
            }

            try
            {
                Statement allowPublicReadStatement = new Statement(StatementEffect.Allow)
                {
                    Principals = new List<Principal>() { Principal.AllUsers },
                    Actions = new List<ActionIdentifier>() { S3ActionIdentifiers.GetObject },
                    Resources = new List<Resource>() { ResourceFactory.NewS3ObjectResource(request.BucketName, "*") },
                };

                Statement denyListingStatement = new Statement(StatementEffect.Deny)
                {
                    Principals = new List<Principal>() { Principal.Anonymous },
                    Actions = new List<ActionIdentifier>() { S3ActionIdentifiers.ListBucket },
                    Resources = new List<Resource>() { ResourceFactory.NewS3BucketResource(request.BucketName) },
                };

                Policy policy = new Policy()
                {
                    Statements = new List<Statement>() { allowPublicReadStatement, denyListingStatement }
                };

                string policyJson = policy.ToJson();

                PutBucketPolicyResponse response = await client.PutBucketPolicyAsync(request.BucketName, policyJson);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.CreateStorageContainer, ex, "Unable to apply policy to storage container");
            }
        }

        public async Task<(bool result, string url)> StoreFileAsync(string containerName, string fileName, IFormFile file, bool compressImage = false)
        {
            try
            {
                using Stream fileStream = file.OpenReadStream();

                long fileMaxSize = 512 * 1024;

                if (compressImage && fileStream.Length > fileMaxSize)
                {
                    (Image Image, IImageFormat Format) imageWithFormat = await Image.LoadWithFormatAsync(fileStream);

                    fileStream.Close();

                    using var image = imageWithFormat.Image;

                    bool isPng = imageWithFormat.Format.DefaultMimeType.Contains("png", StringComparison.InvariantCultureIgnoreCase);

                    IImageEncoder imageEncoder = getImageEncoder(image, isPng);

                    using MemoryStream memoryStream = new MemoryStream();

                    await image.SaveAsync(memoryStream, imageEncoder);

                    return await StoreFileAsync(containerName, fileName, file.ContentType, memoryStream);
                }
                else
                {
                    return await StoreFileAsync(containerName, fileName, file.ContentType, fileStream);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.StoreFileInContainer, ex,
                    "Unable to save file {0} in container {1}", fileName, containerName);
            }

            return (false, string.Empty);
        }

        public async Task<(bool result, string url)> StoreImageAsync(string containerName, string fileName, Stream stream, bool compressImage = false)
        {
            try
            {
                long fileMaxSize = 512 * 1024;

                if (stream.Position != 0)
                {
                    stream.Seek(0, SeekOrigin.Begin);
                }

                if (compressImage && stream.Length > fileMaxSize)
                {
                    (Image Image, IImageFormat Format) imageWithFormat = await Image.LoadWithFormatAsync(stream);

                    stream.Close();

                    using var image = imageWithFormat.Image;

                    bool isPng = imageWithFormat.Format.DefaultMimeType.Contains("png", StringComparison.InvariantCultureIgnoreCase);

                    IImageEncoder imageEncoder = getImageEncoder(image, isPng);

                    using MemoryStream memoryStream = new MemoryStream();

                    await image.SaveAsync(memoryStream, imageEncoder);

                    string fileExtension = isPng ? "png" : "jpeg";

                    string completeImageName = $"{fileName}.{fileExtension}";

                    return await StoreFileAsync(containerName, completeImageName, imageWithFormat.Format.DefaultMimeType, memoryStream);
                }
                else
                {
                    IImageFormat format = await Image.DetectFormatAsync(stream);

                    bool isPng = format.DefaultMimeType.Contains("png", StringComparison.InvariantCultureIgnoreCase);

                    string fileExtension = isPng ? "png" : "jpeg";

                    string completeImageName = $"{fileName}.{fileExtension}";

                    if (stream.Position != 0)
                    {
                        stream.Seek(0, SeekOrigin.Begin);
                    }

                    return await StoreFileAsync(containerName, completeImageName, format.DefaultMimeType, stream);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.StoreFileInContainer, ex,
                    "Unable to imageS file {0} in container {1}", fileName, containerName);
            }

            return (false, string.Empty);
        }

        public async Task<(bool result, string url)> StoreFileAsync(string containerName, string fileName, string contentType, Stream fileStream)
        {
            bool result = true;
            string url = string.Empty;

            try
            {
                var request = new PutObjectRequest()
                {
                    BucketName = containerName,
                    Key = fileName,
                    ContentType = contentType,
                    InputStream = fileStream,
                    CannedACL = S3CannedACL.PublicRead
                };

                var response = await client.PutObjectAsync(request);

                if (response.HttpStatusCode.IsSuccessStatusCode())
                {
                    url = string.Format(configuration.FormattedFileUrl, containerName, fileName);
                }
                else
                {
                    result = false;
                }
            }
            catch (Exception ex)
            {
                result = false;

                logger.LogWarning(LoggingEvents.StoreFileInContainer, ex,
                    "Unable to save file {0} in container {1}", fileName, containerName);
            }

            return (result, url);
        }

        public async Task<bool> DeleteFilesAsync(string containerName, string prefix)
        {
            bool result;

            try
            {
                var request = new ListObjectsRequest()
                {
                    BucketName = containerName,
                    Prefix = prefix
                };

                var response = await client.ListObjectsAsync(request);

                result = response.HttpStatusCode.IsSuccessStatusCode();

                if (result)
                {
                    foreach (var file in response.S3Objects)
                    {
                        await DeleteFileAsync(containerName, file.Key);
                    }
                }
            }
            catch (Exception ex)
            {
                result = false;

                logger.LogWarning(LoggingEvents.DeleteFilesFromContainer, ex,
                    "Unable to delete files with prefix {0} from container {1}", prefix, containerName);
            }

            return result;
        }

        public async Task<bool> DeleteFileAsync(string containerName, string fileName)
        {
            bool result;

            try
            {
                var request = new DeleteObjectRequest()
                {
                    BucketName = containerName,
                    Key = fileName,
                };

                var response = await client.DeleteObjectAsync(request);

                result = response.HttpStatusCode.IsSuccessStatusCode();
            }
            catch (Exception ex)
            {
                result = false;

                logger.LogWarning(LoggingEvents.DeleteFileFromContainer, ex,
                    "Unable to delete file {0} from container {1}", fileName, containerName);
            }

            return result;
        }

        public async Task CompressAllImagesAsync()
        {
            logger.LogCritical("Started Images Compression At: {0}", DateTime.Now);

            await CompressImagesInDirectoryAsync("/minio/humhum-backend-menus");
            await CompressImagesInDirectoryAsync("/minio/humhum-backend-products");
            await CompressImagesInDirectoryAsync("/minio/humhum-backend-advertisements");

            logger.LogCritical("Finished Images Compression At: {0}", DateTime.Now);
        }

        public async Task CompressImagesInDirectoryAsync(string path)
        {
            try
            {
                DirectoryInfo directory = new DirectoryInfo(path);

                long fileMaxSize = 512 * 1024;

                foreach (FileInfo file in directory.EnumerateFiles())
                {
                    if (file.Length < fileMaxSize)
                    {
                        continue;
                    }

                    await CompressFileAsync(file);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.StorageService, ex, "Failed to compress images in directory: {0}", path);
            }
        }

        public async Task CompressFileAsync(FileInfo file)
        {
            try
            {
                using FileStream fileStream = file.OpenRead();

                (Image Image, IImageFormat Format) imageWithFormat = await Image.LoadWithFormatAsync(fileStream);

                fileStream.Close();

                using var image = imageWithFormat.Image;

                bool isPng = imageWithFormat.Format.DefaultMimeType.Contains("png", StringComparison.InvariantCultureIgnoreCase);

                IImageEncoder imageEncoder = getImageEncoder(image, isPng);

                await image.SaveAsync(file.FullName, imageEncoder);
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.StorageService, ex, "Failed to compress image file: {0}", file.FullName);
            }
        }

        private IImageEncoder getImageEncoder(Image image, bool isPng)
        {
            Size original = image.Size();

            double maxWidth = 1280;
            double maxHeight = 1280;

            Size resultSize;

            if (original.Width > maxWidth || original.Height > maxHeight)
            {

                double percent = Math.Min(maxWidth / original.Width, maxHeight / original.Height);

                resultSize = new Size((int)Math.Floor(original.Width * percent), (int)Math.Floor(original.Height * percent));
            }
            else
            {
                resultSize = original;
            }

            image.Mutate(x => x
                .Resize(new ResizeOptions
                {
                    Mode = ResizeMode.Max,
                    Size = resultSize
                }));

            IImageEncoder imageEncoder = isPng ? new PngEncoder
            {
                Quantizer = KnownQuantizers.Wu,
                CompressionLevel = PngCompressionLevel.BestCompression
            } : new JpegEncoder()
            {
                Quality = 80
            };

            return imageEncoder;
        }

        public StorageConfiguration GetConfiguration()
        {
            return configuration;
        }
    }
}