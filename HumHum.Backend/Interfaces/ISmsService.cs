using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface ISmsService
    {
        Task<bool> SendSmsAsync(string mobileNumber, string message, bool isArabic);
    }
}
