using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Globalization;
using System.Net.Http;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class FourJawalySmsService : ISmsService
    {
        private readonly IHttpClientFactory clientFactory;
        private readonly SmsConfiguration configuration;
        private readonly ILogger<FourJawalySmsService> logger;

        public FourJawalySmsService(IHttpClientFactory clientFactory, IOptions<SmsConfiguration> smsConfiguration,
            ILogger<FourJawalySmsService> logger)
        {
            this.clientFactory = clientFactory;
            this.configuration = smsConfiguration.Value;
            this.logger = logger;
        }

        public async Task<bool> SendSmsAsync(string mobileNumber, string message, bool isArabic)
        {
            bool result;
            try
            {
                string mobileNumberWithoutPlus = mobileNumber.Replace("+", "");

                string unicode = isArabic ? "u" : "e";

                string requestUrl = string.Format(CultureInfo.InvariantCulture, configuration.SmsGatewayUrl, configuration.Username,
                    configuration.Password, mobileNumberWithoutPlus, message, configuration.Sender, unicode);

                using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl);

                using var client = clientFactory.CreateClient();

                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead);

                if (!response.IsSuccessStatusCode)
                {
                    return false;
                }

                string resultCode = await response.Content.ReadAsStringAsync();

                result = resultCode == "100";
            }
            catch (Exception ex)
            {
                result = false;

                logger.LogWarning(LoggingEvents.SendSMS, ex, "Failed to send sms");
            }

            return result;
        }
    }
}
