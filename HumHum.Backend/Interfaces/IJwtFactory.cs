using System.Security.Claims;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IJwtFactory
    {
        Task<string> GetCaptainTokenAsync(string mobileNumber, ClaimsIdentity identity);

        Task<string> GetClientTokenAsync(string mobileNumber, ClaimsIdentity identity);

        Task<string> GetEmployeeTokenAsync(string mobileNumber, ClaimsIdentity identity);

        Task<string> GetOperatorTokenAsync(string username, ClaimsIdentity identity);

        ClaimsIdentity GenerateClaimsIdentity(string id, string uid, string role, string mobileNumber, string authenticationScheme);
    }
}
