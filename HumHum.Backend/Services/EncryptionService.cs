using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class EncryptionService : IEncryptionService
    {
        private static Random random = new Random();

        private readonly ILogger<EncryptionService> logger;

        public EncryptionService(ILogger<EncryptionService> logger)
        {
            this.logger = logger;
        }

        public async Task<string> GenerateRandomSerialAsync(bool isNumeric, int length)
        {
            var result = await Task.Run(function: () =>
            {
                try
                {
                    string chars = isNumeric ? "0123456789" : "0123456789abcdefghijklmnopqrstuvwxyz";
                    string randomSerial = new string(
                        value: Enumerable.Repeat(chars, length)
                                  .Select(selector: s => s[random.Next(maxValue: s.Length)])
                                  .ToArray());

                    return randomSerial.ToUpperInvariant();
                }
                catch (Exception ex)
                {
                    logger.LogWarning(LoggingEvents.GenerateRandomSerial, ex, "Failed to generate random serial");
                }

                return "";
            });

            return result;
        }

        public async Task<string> GenerateSecureTokenAsync(int length)
        {
            return await Task.Run(function: () =>
            {
                string result = "";

                using RandomNumberGenerator rg = RandomNumberGenerator.Create();

                try
                {
                    byte[] data = new byte[length * 8];
                    rg.GetBytes(data: data);
                    result = Convert.ToBase64String(inArray: data);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(LoggingEvents.GenerateSecureToken, ex, "Failed to generate secure token");
                }

                return result;
            });
        }

        public async Task<string> HashSHA512Async(string token)
        {
            return await Task.Run(function: () =>
            {
                string result = "";

                using var algorithm = SHA512.Create();

                try
                {
                    var bytes = algorithm.ComputeHash(buffer: Encoding.UTF8.GetBytes(token));
                    result = BitConverter.ToString(value: bytes).Replace(oldValue: "-", newValue: "").ToLower();
                }
                catch (Exception ex)
                {
                    logger.LogWarning(LoggingEvents.HashSHA512, ex, "Failed to hash using SHA 512");
                }

                return result;
            });
        }

        public async Task<string> HashSHA256Async(string token)
        {
            return await Task.Run(function: () =>
            {
                string result = "";

                using var algorithm = SHA256.Create();

                try
                {
                    var bytes = algorithm.ComputeHash(buffer: Encoding.UTF8.GetBytes(token));
                    result = BitConverter.ToString(value: bytes).Replace(oldValue: "-", newValue: "").ToLower();
                }
                catch (Exception ex)
                {
                    logger.LogWarning(LoggingEvents.HashSHA256, ex, "Failed to hash using SHA 256");
                }

                return result;
            });
        }

        public static int GetRandomInt(int minimum, int maximum) => random.Next(minimum, maximum);
    }
}
