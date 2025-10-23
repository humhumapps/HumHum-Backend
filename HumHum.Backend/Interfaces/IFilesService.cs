using Microsoft.AspNetCore.Http;

namespace HumHum.Backend.Interfaces
{
    public interface IFilesService
    {
        (bool result, int code) ValidateFiles(IFormFile[] files, string[] allowedExtensions, long maxSize);

        string CreateFileName(string id, IFormFile file);

        string CreateFileName(string id, string fileName);
    }
}
