using HumHum.Backend.Models;
using Microsoft.AspNetCore.Http;
using System.IO;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IStorageService
    {
        Task InitializeContainersAsync();

        Task<(bool result, string url)> StoreFileAsync(string containerName, string fileName, IFormFile file, bool compressImage = false);

        Task<(bool result, string url)> StoreFileAsync(string containerName, string fileName, string contentType, Stream fileStream);

        Task<(bool result, string url)> StoreImageAsync(string containerName, string fileName, Stream stream, bool compressImage = false);

        Task<bool> DeleteFilesAsync(string containerName, string prefix);

        Task<bool> DeleteFileAsync(string containerName, string fileName);

        Task CompressAllImagesAsync();

        StorageConfiguration GetConfiguration();
    }
}
