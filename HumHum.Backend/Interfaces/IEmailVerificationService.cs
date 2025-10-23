using HumHum.Backend.ApiModels;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IEmailVerificationService
    {
        Task<ApiResponse> SendManagerVerificationAsync(string email, string deviceId);
    }
}
