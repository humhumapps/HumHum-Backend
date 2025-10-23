using Microsoft.IdentityModel.Tokens;
using System;
using System.Threading.Tasks;

namespace HumHum.Backend.Models
{
    public class JwtIssuerOptions
    {
        public string CaptainsIssuer { get; set; }
        public string CaptainsAudience { get; set; }
        public SigningCredentials CaptainsSigningCredentials { get; set; }

        public string ClientsIssuer { get; set; }
        public string ClientsAudience { get; set; }
        public SigningCredentials ClientsSigningCredentials { get; set; }

        public string PartnersEmployeesIssuer { get; set; }
        public string PartnersEmployeesAudience { get; set; }
        public SigningCredentials PartnersEmployeesSigningCredentials { get; set; }

        public string OperatorsIssuer { get; set; }
        public string OperatorsAudience { get; set; }
        public SigningCredentials OperatorsSigningCredentials { get; set; }

        public DateTime Expiration => IssuedAt.Add(ValidFor);

        public DateTime NotBefore => DateTime.UtcNow;

        public DateTime IssuedAt => DateTime.UtcNow;

        public TimeSpan ValidFor { get; set; } = TimeSpan.FromDays(180);

        public Func<Task<string>> JtiGenerator =>
          () => Task.FromResult(Guid.NewGuid().ToString());
    }
}
