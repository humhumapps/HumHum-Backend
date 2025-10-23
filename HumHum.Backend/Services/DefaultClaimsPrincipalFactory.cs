using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using System.Collections.Generic;
using System.Security.Claims;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class DefaultClaimsPrincipalFactory : IClaimsPrincipalFactory
    {
        public ClaimsPrincipal CreateClaimsPrincipal(ApiKey apiKey)
        {
            var claims = new[] { new Claim(ClaimTypes.Name, apiKey.Name), new Claim(ClaimTypes.Role, value: apiKey.Role) };
            var identity = new ClaimsIdentity(claims, Global.ApiKeysScheme);
            var identities = new List<ClaimsIdentity> { identity };
            var principal = new ClaimsPrincipal(identities);

            return principal;
        }
    }
}
