using HumHum.Backend.ApiModels;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface ISmsVerificationService
    {
        Task<ApiResponse> SendCaptainVerificationAsync(string mobileNumber, string deviceId);

        Task<ApiResponse> SendClientVerificationAsync(string mobileNumber, string deviceId);

        Task<ApiResponse> SendEmployeeVerificationAsync(string mobileNumber, string deviceId);
    }
}
