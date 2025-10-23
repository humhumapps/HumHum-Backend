using HumHum.Backend.ApiModels.Foodics.Auth;
using HumHum.Backend.Extensions;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class FoodicsApiService
    {
        private readonly MongoDatabaseRepository repository;
        private readonly HttpClient client;
        private readonly FoodicsConfig config;
        private readonly JsonSerializerSettings serializerSettings;
        private readonly ILogger<FoodicsApiService> logger;

        public FoodicsApiService(IOptions<MongoConnectionSettings> settings,
            HttpClient client,
            IOptions<FoodicsConfig> config,
            ILogger<FoodicsApiService> logger)
        {
            this.repository = new MongoDatabaseRepository(settings, logger);
            this.client = client;
            this.config = config.Value;
            this.logger = logger;

            serializerSettings = new JsonSerializerSettings()
            {
                ContractResolver = new CamelCasePropertyNamesContractResolver(),
                Converters = new List<JsonConverter>()
                {
                    new IsoDateTimeConverter()
                    {
                        Culture = CultureInfo.InvariantCulture
                    },
                    new StringEnumConverter()
                },
                NullValueHandling = NullValueHandling.Ignore,
                MissingMemberHandling = MissingMemberHandling.Ignore
            };
        }

        public async Task<FoodicsAccessTokenResponse> RequestAccessToken(FoodicsAccessTokenRequest request)
        {
            try
            {
                string url = $"{config.ApiUrl}/oauth/token";

                string json = JsonConvert.SerializeObject(request, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    throw new Exception($"Requesting Foodics access token failed, response status code is {result?.statusCode.ToString()}, server response is: {Environment.NewLine}{result?.response}{Environment.NewLine} request json is: {Environment.NewLine}{json}");
                }

                FoodicsAccessTokenResponse response = JsonConvert.DeserializeObject<FoodicsAccessTokenResponse>(result.Value.response, serializerSettings);

                return response;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.FoodicsApiService, ex, "Failed to request Foodics access token");
            }

            return null;
        }

        private async Task<(HttpStatusCode statusCode, string response)?> performRequestAsync(string url, HttpMethod method, HttpContent content)
        {
            try
            {
                using var request = new HttpRequestMessage(method, url);

                if (content != null)
                    request.Content = content;

                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead);
                string serverResponse = await response.Content.ReadAsStringAsync();

                bool result = response.IsSuccessStatusCode;

                return new(response.StatusCode, serverResponse);
            }
            catch (Exception ex)
            {
                logger.LogError(eventId: LoggingEvents.FoodicsApiService, ex, "Failed Foodics api call!");
            }

            return null;
        }
    }
}
