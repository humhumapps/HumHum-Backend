using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class UrwayPaymentService
    {
        private readonly IHttpClientFactory clientFactory;
        private readonly IEncryptionService encryptionService;
        private readonly UrwayPaymentConfig config;
        private readonly ILogger<UrwayPaymentService> logger;

        public UrwayPaymentService(IHttpClientFactory clientFactory,
            IEncryptionService encryptionService,
            IOptions<UrwayPaymentConfig> config,
            ILogger<UrwayPaymentService> logger)
        {
            this.clientFactory = clientFactory;
            this.encryptionService = encryptionService;
            this.config = config.Value;
            this.logger = logger;
        }

        public async Task<UrwayPaymentReponse> PerformPaymentApiAction(string paymentAction, ObjectId paymentId, decimal amount, string urWayPaymentId = null, string udf1 = null, string udf2 = null)
        {
            try
            {
                string amountFormatted = string.Format(CultureInfo.InvariantCulture, "{0:0.00}", amount);

                string hashString = string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}|{5}", paymentId.ToString(), config.TerminalId, config.TerminalPassword, config.MerchantKey, amountFormatted, "SAR");

                string hash = await encryptionService.HashSHA256Async(hashString);

                string serverIpAddress = await GetServerIpAddressAsync();

                UrwayPaymentRequest paymentRequest = new UrwayPaymentRequest()
                {
                    TrackId = paymentId.ToString(),
                    TerminalId = config.TerminalId,
                    Password = config.TerminalPassword,
                    Action = paymentAction,
                    MerchantIp = serverIpAddress,
                    Country = "Saudi Arabia",
                    Currency = "SAR",
                    Amount = amountFormatted,
                    RequestHash = hash,
                    CustomerEmail = config.BillingEmail,
                };

                if (urWayPaymentId != null)
                {
                    paymentRequest.TransId = urWayPaymentId;
                }

                if (udf1 != null)
                {
                    paymentRequest.Udf1 = udf1;
                }

                if (udf2 != null)
                {
                    paymentRequest.Udf2 = udf2;
                }

                string json = await JsonConvertUtils.SerializeAsync(paymentRequest);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(config.RequestUrl, HttpMethod.Post, content, new());

                if (result?.statusCode != HttpStatusCode.OK)
                {
                    logger.LogWarning(LoggingEvents.UrwayPaymentApiService, "Failed to perform URWay payment request with id: {0} and server response: {1}", paymentId, result?.response);

                    return null;
                }

                UrwayPaymentReponse paymentResponse = await JsonConvertUtils.DeserializeAsync<UrwayPaymentReponse>(result.Value.response);

                return paymentResponse;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.UrwayPaymentApiService, ex, "Failed to perform URWay payment request with id: {0}", paymentId);
            }

            return null;
        }

        private async Task<string> GetServerIpAddressAsync()
        {
            try
            {
                string hostName = Dns.GetHostName();

                IPAddress[] ipAddresses = await Dns.GetHostAddressesAsync(hostName);

                return ipAddresses.FirstOrDefault(ipAddress =>
                {
                    if (ipAddress.AddressFamily != AddressFamily.InterNetwork)
                    {
                        return false;
                    }

                    string ipAddressString = ipAddress.ToString();

                    if (ipAddressString == "localhost")
                    {
                        return false;
                    }

                    int[] ipParts = ipAddressString.Split(new string[] { "." }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => int.Parse(s)).ToArray();

                    if (ipParts[0] == 10 ||
                        (ipParts[0] == 192 && ipParts[1] == 168) ||
                        (ipParts[0] == 172 && (ipParts[1] >= 16 && ipParts[1] <= 31)))
                    {
                        return true;
                    }
                    else
                    {
                        return false;
                    }
                })?.ToString() ?? config.DefalutIpAddress;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.UrwayPaymentApiService, ex, "Failed to get server ip address");
            }

            return config.DefalutIpAddress;
        }

        private async Task<(HttpStatusCode statusCode, string response)?> performRequestAsync(string url, HttpMethod method, HttpContent content, Dictionary<string, string> headers)
        {
            try
            {
                using var request = new HttpRequestMessage(method, url);

                foreach (var header in headers)
                {
                    request.Headers.TryAddWithoutValidation(name: header.Key, value: header.Value);
                }

                if (content != null)
                    request.Content = content;

                using var client = clientFactory.CreateClient();

                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead);
                string serverResponse = await response.Content.ReadAsStringAsync();

                bool result = response.IsSuccessStatusCode;

                return new(response.StatusCode, serverResponse);
            }
            catch (Exception ex)
            {
                logger.LogWarning(eventId: LoggingEvents.UrwayPaymentApiService, ex, "Failed Urway api call!");
            }

            return null;
        }
    }
}
