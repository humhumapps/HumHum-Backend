using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class GoogleReCaptchaService
    {
        private readonly IHttpClientFactory clientFactory;
        public readonly GoogleReCaptchaConfiguration options;
        private readonly ILogger<GoogleReCaptchaService> logger;

        public GoogleReCaptchaService(IHttpClientFactory clientFactory, IOptions<GoogleReCaptchaConfiguration> options,
            ILogger<GoogleReCaptchaService> logger)
        {
            this.clientFactory = clientFactory;
            this.options = options.Value;
            this.logger = logger;
        }

        public async Task<bool> IsValidAsync(string response)
        {
            try
            {
                using HttpClient client = clientFactory.CreateClient();

                string url = $"https://www.google.com/recaptcha/api/siteverify";

                FormUrlEncodedContent content = new FormUrlEncodedContent(new Dictionary<string, string> {
                    {"secret" , options.SecretKey },
                    {"response" , response }
                });

                using HttpResponseMessage verificationResponse = await client.PostAsync(url, content);

                string stringResponse = await verificationResponse.Content.ReadAsStringAsync();

                JObject json = JObject.Parse(stringResponse);

                bool? success = (bool?)json.GetValue("success");

                if (success == true)
                    return true;
            }
            catch (Exception ex)
            {
                //
                logger.LogWarning(LoggingEvents.ValidateGoogleReCaptcha, ex, "Failed to verify Google ReCaptcha");
            }

            return false;
        }
    }
}
