using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IEncryptionService
    {
        Task<string> GenerateRandomSerialAsync(bool isNumeric, int length);

        Task<string> GenerateSecureTokenAsync(int length);

        Task<string> HashSHA512Async(string token);

        Task<string> HashSHA256Async(string token);
    }
}
