using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class ApiKeysAuthenticationHandler : AuthenticationHandler<ApiKeysAuthenticationOptions>
    {
        private readonly IApiKeysCacheService cacheService;
        private readonly IClaimsPrincipalFactory claimsPrincipalFactory;
        private readonly ApiKeysAuthenticationOptions options;

        public ApiKeysAuthenticationHandler(IOptionsMonitor<ApiKeysAuthenticationOptions> optionsMonitor,
            ILoggerFactory loggerFactory,
            UrlEncoder encoder,
            ISystemClock clock,
            IApiKeysCacheService cacheService,
            IClaimsPrincipalFactory claimsPrincipalFactory) : base(optionsMonitor, loggerFactory, encoder, clock)
        {
            this.cacheService = cacheService;
            this.claimsPrincipalFactory = claimsPrincipalFactory;
            options = optionsMonitor.CurrentValue;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(ApiKeysAuthenticationOptions.HeaderName, out var apiKeyValue) || apiKeyValue.Count != 1)
            {
                if (options.NoApiKeyHeaderLog is { } noApiKeyHeaderLog)
                {
                    Logger.Log(noApiKeyHeaderLog.Item1, noApiKeyHeaderLog.Item2, ApiKeysAuthenticationOptions.HeaderName);
                }

                return AuthenticateResult.Fail(options.FailureMessage);
            }

            ApiKey apiKey = await cacheService.GetApiKey(apiKeyValue);

            if (apiKey == null)
            {
                if (options.InvalidApiKeyLog is { } invalidApiKeyLog)
                {
                    Logger.Log(invalidApiKeyLog.Item1, invalidApiKeyLog.Item2, apiKey);
                }

                return AuthenticateResult.Fail(options.FailureMessage);
            }

            if (!string.IsNullOrEmpty(options.ApiKeyOwnerIdLogScopeName))
            {
                Logger.BeginScope(options.ApiKeyOwnerIdLogScopeName, apiKey);
            }

            if (options.ValidApiKeyLog is { } validApiKeyLog)
            {
                Logger.Log(validApiKeyLog.Item1, validApiKeyLog.Item2);
            }

            var principal = claimsPrincipalFactory.CreateClaimsPrincipal(apiKey);

            var ticket = new AuthenticationTicket(principal, Global.ApiKeysScheme);

            return AuthenticateResult.Success(ticket);
        }
    }
}
