using HumHum.Backend.ApiModels.FourJawaly;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class NewFourJawalySmsService : ISmsService
    {
        private readonly IHttpClientFactory clientFactory;
        private readonly SmsConfiguration configuration;
        private readonly JsonSerializerSettings serializerSettings;
        private readonly ILogger<NewFourJawalySmsService> logger;

        public NewFourJawalySmsService(IHttpClientFactory clientFactory, IOptions<SmsConfiguration> smsConfiguration,
            ILogger<NewFourJawalySmsService> logger)
        {
            this.clientFactory = clientFactory;
            this.configuration = smsConfiguration.Value;
            serializerSettings = new JsonSerializerSettings()
            {
                ContractResolver = new CamelCasePropertyNamesContractResolver(),
                Converters = new List<JsonConverter>()
                {
                    new IsoDateTimeConverter()
                    {
                        Culture = CultureInfo.InvariantCulture,
                        DateTimeFormat = Const.Formats.Html5Date
                    }
                },
                NullValueHandling = NullValueHandling.Ignore,
                MissingMemberHandling = MissingMemberHandling.Ignore
            };
            this.logger = logger;
        }

        public async Task<bool> SendSmsAsync(string mobileNumber, string message, bool isArabic)
        {
            bool result;

            try
            {
                string mobileNumberWithoutPlus = mobileNumber.Replace("+", "");

                FourJawalySendSmsRequest model = new FourJawalySendSmsRequest()
                {
                    Messages = new FourJawalyMessage[]
                    {
                        new FourJawalyMessage()
                        {
                            Text = message,
                            Numbers = new string[]
                            {
                                mobileNumberWithoutPlus
                            },
                            Sender = configuration.Sender
                        }
                    }
                };

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, configuration.SmsGatewayUrl);

                byte[] credentials = Encoding.ASCII.GetBytes($"{configuration.Username}:{configuration.Password}");

                string encodedCredentials = Convert.ToBase64String(credentials);

                string basicAuthHeader = $"Basic {encodedCredentials}";

                request.Headers.TryAddWithoutValidation(name: "Authorization", value: basicAuthHeader);

                request.Content = content;

                using var client = clientFactory.CreateClient();

                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead);

                if (!response.IsSuccessStatusCode)
                {
                    return false;
                }

                string responseJson = await response.Content.ReadAsStringAsync();

                JObject sendSmsResponse = JObject.Parse(responseJson);

                int? resultCode = (int?)(sendSmsResponse["code"] as JValue);

                result = resultCode == 200;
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
