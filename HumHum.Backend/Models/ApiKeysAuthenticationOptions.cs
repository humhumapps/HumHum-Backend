using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;

namespace HumHum.Backend.Models
{
    public class ApiKeysAuthenticationOptions : AuthenticationSchemeOptions
    {
        public static string HeaderName { get; set; } = "X-API-KEY";

        //public static string DefaultScheme { get; set; } = "ApiKey";

        public (LogLevel, string)? NoApiKeyHeaderLog { get; set; } = (LogLevel.Information, "An API request was received without the {HeaderName} header.");

        public (LogLevel, string)? InvalidApiKeyLog { get; set; } = (LogLevel.Warning, "An API request was received with an invalid API Key: {ApiKey}.");

        public string ApiKeyOwnerIdLogScopeName { get; set; } = "{ApiKeyOwnerId}";

        public (LogLevel, string)? ValidApiKeyLog { get; set; } = (LogLevel.Information, "Client authenticated.");

        public string FailureMessage { get; set; } = "Invalid API Key";
    }
}
