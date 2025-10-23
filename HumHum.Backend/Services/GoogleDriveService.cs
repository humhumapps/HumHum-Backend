using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace HumHum.Backend.Misc
{
    public class GoogleDriveService
    {
        private readonly GoogleApplicationCredentials credentialsConfig;
        private readonly ILogger<GoogleDriveService> logger;

        public GoogleDriveService(IOptions<GoogleApplicationCredentials> credentialsConfig, ILogger<GoogleDriveService> logger)
        {
            this.credentialsConfig = credentialsConfig.Value;
            this.logger = logger;
        }

        public async Task<Stream> DriveDownloadFile(string url)
        {
            try
            {
                GoogleCredential credential = GoogleCredential
                    .FromJson(credentialsConfig.CredentialsJson)
                    .CreateScoped(DriveService.Scope.Drive);

                var service = new DriveService(new BaseClientService.Initializer
                {
                    HttpClientInitializer = credential,
                    ApplicationName = "HumHum"
                });

                string fileId = new Regex(@"\/d\/(.+)\/", RegexOptions.IgnoreCase).Match(url)
                    .Groups[0].Value.TrimStart('/', 'd').Trim('/');

                var request = service.Files.Get(fileId);

                MemoryStream stream = new MemoryStream();

                await request.DownloadAsync(stream);

                return stream;
            }
            catch (Exception ex)
            {
                if (ex is AggregateException)
                {
                    logger.LogError(ex, "Google Drive credential not found");
                }
                else
                {
                    logger.LogError(ex, "Google Drive error");
                }
            }

            return null;
        }
    }
}
