using HumHum.Backend.Interfaces;
using HumHum.Backend.Models;
using Microsoft.Extensions.Options;
using System;
using System.Security.Cryptography;

namespace HumHum.Backend.Services
{
    public class ApiKeysService : IApiKeysService
    {
        private readonly ApiKeyGenerationOptions _options;

        public ApiKeysService(IOptions<ApiKeyGenerationOptions> options)
        {
            _options = options.Value;
        }

        public string GenerateApiKey()
        {
            var bytes = RandomNumberGenerator.GetBytes(_options.LengthOfKey);

            string base64String = Convert.ToBase64String(bytes);

            if (_options.GenerateUrlSafeKeys)
            {
                base64String = base64String
                    .Replace("+", "-")
                    .Replace("/", "_");
            }

            var keyLength = _options.LengthOfKey - _options.KeyPrefix!.Length;

            return _options.KeyPrefix + base64String[..keyLength];
        }
    }
}
