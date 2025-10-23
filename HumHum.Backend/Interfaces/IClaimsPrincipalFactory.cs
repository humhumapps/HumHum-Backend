using HumHum.Backend.DataModels;
using HumHum.Backend.Models;
using System.Security.Claims;

namespace HumHum.Backend.Interfaces
{
    public interface IClaimsPrincipalFactory
    {
        ClaimsPrincipal CreateClaimsPrincipal(ApiKey apiKey);
    }
}
