using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Principal;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class JwtFactory : IJwtFactory
    {
        private readonly JwtIssuerOptions _options;

        public JwtFactory(IOptions<JwtIssuerOptions> options)
        {
            _options = options.Value;
            ThrowIfInvalidOptions(options: _options);
        }

        public ClaimsIdentity GenerateClaimsIdentity(string id, string uid, string role, string username, string authenticationScheme)
        {
            return new ClaimsIdentity(identity: new GenericIdentity(name: username, authenticationScheme), claims: new[]
            {
                new Claim(Const.Parameters.Id, value: id),
                new Claim(Const.Global.Uid, value: uid),
                new Claim(ClaimTypes.Role, value: role)
            });
        }

        public async Task<string> GetCaptainTokenAsync(string mobileNumber, ClaimsIdentity identity)
        {
            return await GetEncodedTokenAsync(issuer: _options.CaptainsIssuer, audiance: _options.CaptainsAudience,
                username: mobileNumber, identity: identity, signingCredentials: _options.CaptainsSigningCredentials);
        }

        public async Task<string> GetClientTokenAsync(string mobileNumber, ClaimsIdentity identity)
        {
            return await GetEncodedTokenAsync(issuer: _options.ClientsIssuer, audiance: _options.ClientsAudience,
                username: mobileNumber, identity: identity, signingCredentials: _options.ClientsSigningCredentials);
        }

        public async Task<string> GetEmployeeTokenAsync(string mobileNumber, ClaimsIdentity identity)
        {
            return await GetEncodedTokenAsync(issuer: _options.PartnersEmployeesIssuer, audiance: _options.PartnersEmployeesAudience,
                username: mobileNumber, identity: identity, signingCredentials: _options.PartnersEmployeesSigningCredentials);
        }

        public async Task<string> GetOperatorTokenAsync(string username, ClaimsIdentity identity)
        {
            return await GetEncodedTokenAsync(issuer: _options.OperatorsIssuer, audiance: _options.OperatorsAudience,
                username: username, identity: identity, signingCredentials: _options.OperatorsSigningCredentials);
        }

        private async Task<string> GetEncodedTokenAsync(string issuer, string audiance, string username,
            ClaimsIdentity identity, SigningCredentials signingCredentials)
        {
            List<Claim> claims = new List<Claim> {
                 new Claim(JwtRegisteredClaimNames.Sub, value: username),
                 new Claim(JwtRegisteredClaimNames.Jti, value: await _options.JtiGenerator()),
                 new Claim(JwtRegisteredClaimNames.Iat, value: ToUnixEpochDate(date: _options.IssuedAt).ToString(), valueType: ClaimValueTypes.Integer64),
             };

            claims.AddRange(identity.Claims);

            // Create the JWT security token and encode it.
            var jwt = new JwtSecurityToken(
                issuer: issuer,
                audience: audiance,
                claims: claims,
                notBefore: _options.NotBefore,
                expires: null,
                signingCredentials: signingCredentials);

            var encodedJwt = new JwtSecurityTokenHandler().WriteToken(token: jwt);

            return encodedJwt;
        }

        private static long ToUnixEpochDate(DateTime date)
            => (long)Math.Round(a: (date.ToUniversalTime() -
                       new DateTimeOffset(year: 1970, month: 1, day: 1, hour: 0, minute: 0, second: 0, offset: TimeSpan.Zero))
                      .TotalSeconds);

        private static void ThrowIfInvalidOptions(JwtIssuerOptions options)
        {
            if (options == null) throw new ArgumentNullException(paramName: nameof(options));

            if (options.ValidFor <= TimeSpan.Zero)
            {
                throw new ArgumentException("Must be a non-zero TimeSpan.", nameof(JwtIssuerOptions.ValidFor));
            }

            if (options.CaptainsSigningCredentials == null)
            {
                throw new ArgumentNullException(nameof(JwtIssuerOptions.CaptainsSigningCredentials));
            }

            if (options.ClientsSigningCredentials == null)
            {
                throw new ArgumentNullException(nameof(JwtIssuerOptions.ClientsSigningCredentials));
            }

            if (options.PartnersEmployeesSigningCredentials == null)
            {
                throw new ArgumentNullException(nameof(JwtIssuerOptions.PartnersEmployeesSigningCredentials));
            }

            if (options.OperatorsSigningCredentials == null)
            {
                throw new ArgumentNullException(nameof(JwtIssuerOptions.OperatorsSigningCredentials));
            }

            if (options.JtiGenerator == null)
            {
                throw new ArgumentNullException(nameof(JwtIssuerOptions.JtiGenerator));
            }
        }
    }
}
