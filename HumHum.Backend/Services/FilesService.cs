using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using Microsoft.AspNetCore.Http;
using System.Globalization;
using System.Linq;

namespace HumHum.Backend.Services
{
    public class FilesService : IFilesService
    {
        public (bool result, int code) ValidateFiles(IFormFile[] files, string[] allowedExtensions, long maxSize)
        {
            bool result = true;
            int code = 0;

            foreach (IFormFile file in files)
            {
                if (file == null || file.FileName == null || !allowedExtensions.Any(predicate: e => file.FileName.ToLower().EndsWith(value: e)))
                {
                    result = false;
                    code = ApiCodes.InvalidFile;
                    break;
                }

                if (file.Length > maxSize)
                {
                    result = false;
                    code = ApiCodes.ExceededMaxSize;
                    break;
                }

            }

            return (result, code);
        }

        public string CreateFileName(string id, IFormFile file) => CreateFileName(id, file.FileName);

        public string CreateFileName(string id, string fileName)
        {
            string[] fileNameParts = fileName.Split(".");

            string extension = fileNameParts[fileNameParts.Length - 1];

            string finalFileName = string.Format(CultureInfo.InvariantCulture, "{0}.{1}", id, extension);

            return finalFileName;
        }
    }
}
