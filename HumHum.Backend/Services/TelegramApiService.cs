using HumHum.Backend.ApiModels.Telegram;
using HumHum.Backend.DataModels;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class TelegramApiService
    {
        private readonly IHttpClientFactory clientFactory;
        private IStringLocalizer<BackgroundServicesResources> localizer;
        private readonly TelegramApiConfiguration telegramConfiguration;
        private readonly ServerConfiguration serverConfiguration;
        private readonly JsonSerializerSettings serializerSettings;
        private readonly ILogger<TelegramApiService> logger;

        public TelegramApiService(IHttpClientFactory clientFactory,
            IStringLocalizer<BackgroundServicesResources> localizer,
            IOptions<TelegramApiConfiguration> telegramConfiguration,
            IOptions<ServerConfiguration> serverConfiguration,
            ILogger<TelegramApiService> logger)
        {
            this.clientFactory = clientFactory;
            this.localizer = localizer;
            this.telegramConfiguration = telegramConfiguration.Value;
            this.serverConfiguration = serverConfiguration.Value;
            this.logger = logger;

            serializerSettings = new JsonSerializerSettings()
            {
                ContractResolver = new DefaultContractResolver()
                {
                    NamingStrategy = new SnakeCaseNamingStrategy()
                },
                Converters = new List<JsonConverter>()
                {
                    new IsoDateTimeConverter()
                    {
                        Culture = CultureInfo.InvariantCulture,
                        DateTimeFormat = Formats.Html5DateTime
                    }
                },
                NullValueHandling = NullValueHandling.Ignore,
                MissingMemberHandling = MissingMemberHandling.Ignore
            };
        }

        public async Task<bool> NotifyNewOrder(Order order, Client client)
        {
            try
            {
                if (!telegramConfiguration.IsEnabled)
                {
                    return false;
                }

                string ordersDetails = $"{serverConfiguration.WebsiteUrl}/Admins/Orders/OrderDetails?id={order.Id}";
                string clientDetails = $"{serverConfiguration.WebsiteUrl}/Admins/Clients/ClientDetails?id={client.Id}";

                string notificationMessage = string.Format(CultureInfo.InvariantCulture, localizer["telegramNewOrderMessageAr"], order.SerialNumber, client.Name, client.MobileNumber, ordersDetails, clientDetails);

                TelegramMessage telegramMessage = new TelegramMessage()
                {
                    ChatId = telegramConfiguration.ChatId,
                    Text = notificationMessage,
                };

                bool result = await SendTelegramMessage(telegramMessage);

                if (!result)
                {
                    logger.LogWarning(LoggingEvents.TelegramAPiService, "Failed to send Telegram order message for order with id {0} and client id {1}", order.Id, client.Id);
                }

                return result;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.TelegramAPiService, ex, "Failed to send Telegram order message for order with id {0} and client id {1}", order.Id, client.Id);
            }

            return false;
        }

        public async Task<bool> NotifyNewClientSupportTicket(ObjectId supportTicketId, string supportTicketSerialNumber, Client client)
        {
            try
            {
                if (!telegramConfiguration.IsEnabled)
                {
                    return false;
                }

                string supportTicket = $"{serverConfiguration.WebsiteUrl}/Admins/TechnicalSupport/ClientSupportChat?id={supportTicketId}";
                string clientDetails = $"{serverConfiguration.WebsiteUrl}/Admins/Clients/ClientDetails?id={client.Id}";

                string notificationMessage = string.Format(CultureInfo.InvariantCulture, localizer["telegramNewClientSupportTicketAr"], supportTicketSerialNumber, client.Name, client.MobileNumber, supportTicket, clientDetails);

                TelegramMessage telegramMessage = new TelegramMessage()
                {
                    ChatId = telegramConfiguration.ChatId,
                    Text = notificationMessage,
                };

                bool result = await SendTelegramMessage(telegramMessage);

                if (!result)
                {
                    logger.LogWarning(LoggingEvents.TelegramAPiService, "Failed to send Telegram client new ticket message for ticket with id {0} and client id {1}", supportTicketId, client.Id);
                }

                return result;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.TelegramAPiService, ex, "Failed to send Telegram client new ticket message for ticket with id {0} and client id {1}", supportTicketId, client.Id);
            }

            return false;
        }

        public async Task<bool> NotifyNewCaptainSupportTicket(ObjectId supportTicketId, string supportTicketSerialNumber, Captain captain)
        {
            try
            {
                if (!telegramConfiguration.IsEnabled)
                {
                    return false;
                }

                string supportTicket = $"{serverConfiguration.WebsiteUrl}/Admins/TechnicalSupport/CaptainSupportChat?id={supportTicketId}";
                string captainDetails = $"{serverConfiguration.WebsiteUrl}/Admins/Captains/CaptainDetails?id={captain.Id}";

                string notificationMessage = string.Format(CultureInfo.InvariantCulture, localizer["telegramNewCaptainSupportTicketAr"], supportTicketSerialNumber, captain.Name, captain.MobileNumber, supportTicket, captainDetails);

                TelegramMessage telegramMessage = new TelegramMessage()
                {
                    ChatId = telegramConfiguration.ChatId,
                    Text = notificationMessage,
                };

                bool result = await SendTelegramMessage(telegramMessage);

                if (!result)
                {
                    logger.LogWarning(LoggingEvents.TelegramAPiService, "Failed to send Telegram captain new ticket message for ticket with id {0} and captain id {1}", supportTicketId, captain.Id);
                }

                return result;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.TelegramAPiService, ex, "Failed to send Telegram captain new ticket message for ticket with id {0} and captain id {1}", supportTicketId, captain.Id);
            }

            return false;
        }

        private async Task<bool> SendTelegramMessage(TelegramMessage telegramMessage)
        {
            string url = string.Format(CultureInfo.InvariantCulture, telegramConfiguration.ApiUrl, telegramConfiguration.ApiKey, "sendMessage");

            string json = await JsonConvertUtils.SerializeAsync(telegramMessage, serializerSettings);

            HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

            (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

            JObject sendMessageResponse = JObject.Parse(result.Value.response);

            bool? isSuccess = (bool?)(sendMessageResponse["ok"] as JValue);

            return isSuccess == true;
        }

        private async Task<(HttpStatusCode statusCode, string response)?> performRequestAsync(string url, HttpMethod method, HttpContent content)
        {
            try
            {
                using var request = new HttpRequestMessage(method, url);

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
                logger.LogWarning(eventId: LoggingEvents.TelegramAPiService, ex, "Failed telegram api call!");
            }

            return null;
        }
    }
}
