using HumHum.Backend.ApiModels.Essaly;
using HumHum.Backend.ApiModels.Essaly.Clients;
using HumHum.Backend.ApiModels.Essaly.Orders;
using HumHum.Backend.ApiModels.Essaly.Stores;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using PhoneNumbers;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class EssalyService
    {
        private readonly IOptions<MongoConnectionSettings> connectionSettings;
        private readonly IHttpClientFactory clientFactory;
        private readonly EssalyConfig config;
        private readonly JsonSerializerSettings serializerSettings;
        private readonly ILogger<EssalyService> logger;

        public EssalyService(IOptions<MongoConnectionSettings> connectionSettings,
            IHttpClientFactory clientFactory,
            IOptions<EssalyConfig> config,
            ILogger<EssalyService> logger)
        {
            this.connectionSettings = connectionSettings;
            this.clientFactory = clientFactory;
            this.config = config.Value;
            this.logger = logger;

            serializerSettings = new JsonSerializerSettings()
            {
                ContractResolver = new CamelCasePropertyNamesContractResolver(),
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

        public async Task<(bool result, List<EssalyVendor> vendors)> SearchVendor(string searchText)
        {
            try
            {
                EssalyVendorSearch model = new EssalyVendorSearch()
                {
                    VendorName = searchText
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "vendor/id-by-name");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    logger.LogError(LoggingEvents.EssalyService, "Failed to search essaly vendor: {0}", searchText);

                    return (false, null);
                }

                EssalyApiResponse<EssalyVendorSearchResponse> response = await JsonConvertUtils.DeserializeAsync<EssalyApiResponse<EssalyVendorSearchResponse>>(result.Value.response, serializerSettings);

                return (true, response.Data.Vendor);
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.EssalyService, ex, "Failed to search essaly vendor: {0}", searchText);
            }

            return (false, null);
        }

        public async Task SendClientToEssaly(Client client)
        {
            try
            {
                if (!config.IsEnabled)
                {
                    return;
                }

                (bool result, EssalySavedClient client) apiResponse = await createCustomer(client);

                if (!apiResponse.result || apiResponse.client == null)
                {
                    return;
                }

                FilterDefinition<Client> clientFilter = Builders<Client>.Filter.Eq(c => c.Id, client.Id);

                UpdateDefinition<Client> clientUpdate = Builders<Client>.Update.Set(c => c.EssalyCustomerId, int.Parse(apiResponse.client.Id));

                MongoDatabaseRepository repository = new MongoDatabaseRepository(connectionSettings, logger);

                await repository.Clients.UpdateOneAsync(clientFilter, clientUpdate);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.EssalyService, ex, "Failed to send client {0} to essaly", client.MobileNumber);
            }
        }

        private async Task<(bool result, EssalySavedClient client)> createCustomer(Client client)
        {
            try
            {
                PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

                var phoneNumber = phoneNumberUtil.Parse(client.MobileNumber, null);

                string mobileNumber = phoneNumberUtil.Format(phoneNumber, PhoneNumberFormat.NATIONAL).Replace(" ", string.Empty);

                EssalyClient model = new EssalyClient()
                {
                    Client = 1,
                    FirstName = client.Name,
                    LastName = "",
                    FirstNameAr = client.Name,
                    LastNameAr = "",
                    Email = client.Email,
                    CountryCode = phoneNumber.CountryCode.ToString(CultureInfo.InvariantCulture),
                    MobileNumber = mobileNumber,
                    Password = "",
                    DeviceId = client.Uid.ToString(),
                    FcmRegToken = "",
                    Lang = client.Language,
                    GroupId = 4
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "user/auth/create-user");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    logger.LogError(LoggingEvents.EssalyService, "Failed to create essaly client: {0}", client.MobileNumber);

                    return (false, null);
                }

                EssalyApiResponse<EssalyCreateClientResponse> response = await JsonConvertUtils.DeserializeAsync<EssalyApiResponse<EssalyCreateClientResponse>>(result.Value.response, serializerSettings);

                return (true, response.Data.User);
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.EssalyService, ex, "Failed to create essaly client: {0}", client.MobileNumber);
            }

            return (false, null);
        }

        public async Task SendClientsToEssaly()
        {
            try
            {
                if (!config.IsEnabled)
                {
                    return;
                }

                MongoDatabaseRepository repository = new MongoDatabaseRepository(connectionSettings, logger);

                FilterDefinition<Client> clientsHasNoEssalyIdFilter = Builders<Client>.Filter.Exists(c => c.EssalyCustomerId, false)
                    | Builders<Client>.Filter.Eq(c => c.EssalyCustomerId, null);

                FilterDefinition<Client> clientsFilter = Builders<Client>.Filter.Eq(c => c.VerifiedMobileNumber, true) & clientsHasNoEssalyIdFilter;

                List<Client> clients = await repository.Clients.Find(clientsFilter).ToListAsync();

                if (clients.Count < 1)
                {
                    return;
                }

                (bool result, Dictionary<ObjectId, int> clients) response = await createCustomers(clients);

                if (!response.result || response.clients.Count < 1)
                {
                    return;
                }

                List<WriteModel<Client>> writes = new List<WriteModel<Client>>();

                foreach (KeyValuePair<ObjectId, int> client in response.clients)
                {
                    FilterDefinition<Client> clientFilter = Builders<Client>.Filter.Eq(c => c.Id, client.Key);

                    UpdateDefinition<Client> clientUpdate = Builders<Client>.Update.Set(c => c.EssalyCustomerId, client.Value);

                    UpdateOneModel<Client> updateClientModel = new UpdateOneModel<Client>(clientFilter, clientUpdate);

                    writes.Add(updateClientModel);
                }

                await repository.Clients.BulkWriteAsync(writes);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.EssalyService, ex, "Failed to send clients to essaly!");
            }
        }

        private async Task<(bool result, Dictionary<ObjectId, int> clients)> createCustomers(List<Client> clients)
        {
            try
            {
                PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

                List<EssalyClient> essalyClients = new List<EssalyClient>();

                ConcurrentDictionary<string, ObjectId> allClients = new ConcurrentDictionary<string, ObjectId>();

                clients.ForEach(client =>
                {
                    var phoneNumber = phoneNumberUtil.Parse(client.MobileNumber, null);

                    string mobileNumber = phoneNumberUtil.Format(phoneNumber, PhoneNumberFormat.NATIONAL).Replace(" ", string.Empty);

                    EssalyClient model = new EssalyClient()
                    {
                        Client = 1,
                        FirstName = client.Name,
                        LastName = "",
                        FirstNameAr = client.Name,
                        LastNameAr = "",
                        Email = client.Email,
                        CountryCode = phoneNumber.CountryCode.ToString(CultureInfo.InvariantCulture),
                        MobileNumber = mobileNumber,
                        Password = "",
                        DeviceId = client.Uid.ToString(),
                        FcmRegToken = "",
                        Lang = client.Language,
                        GroupId = 4
                    };

                    essalyClients.Add(model);

                    allClients.Add(new KeyValuePair<string, ObjectId>(client.MobileNumber, client.Id));
                });

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "user/auth/create-user-bulk");

                string json = await JsonConvertUtils.SerializeAsync(essalyClients, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    logger.LogError(LoggingEvents.EssalyService, "Failed to create essaly clients");

                    return (false, null);
                }

                EssalyApiResponse<EssalyCreateClientsResponse> response = await JsonConvertUtils.DeserializeAsync<EssalyApiResponse<EssalyCreateClientsResponse>>(result.Value.response, serializerSettings);

                Dictionary<ObjectId, int> essalySavedClients = new Dictionary<ObjectId, int>();

                foreach (EssalySavedClient essalySavedClient in response.Data.Response)
                {
                    PhoneNumber phoneNumber = phoneNumberUtil.Parse(essalySavedClient.MobileNumber, "SA");

                    string mobileNumber = phoneNumberUtil.Format(phoneNumber, PhoneNumberFormat.E164);

                    if (allClients.ContainsKey(mobileNumber))
                    {
                        ObjectId clientId = allClients[mobileNumber];

                        essalySavedClients.Add(clientId, int.Parse(essalySavedClient.Id));
                    }
                }

                return (true, essalySavedClients);
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.EssalyService, ex, "Failed to create essaly clients");
            }

            return (false, null);
        }

        public async Task SendOrderToEssaly(ObjectId orderId)
        {
            try
            {
                if (!config.IsEnabled)
                {
                    return;
                }

                MongoDatabaseRepository repository = new MongoDatabaseRepository(connectionSettings, logger);

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

                var orderClientId = new ExpressionFieldDefinition<Order, ObjectId>(o => o.ClientId);

                var clientId = new ExpressionFieldDefinition<Client, ObjectId>(c => c.Id);

                var clientResultField = new ExpressionFieldDefinition<EssalyOrder, EssalyOrderClientData>(o => o.Client).RenderField();

                var lookUpClientStage = PipelineStageDefinitionBuilder.Lookup<Order, Client, BsonDocument>(repository.Database.GetCollection<Client>(), orderClientId, clientId, clientResultField);

                var options = new AggregateUnwindOptions<EssalyOrder>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindClientStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, EssalyOrder>(clientResultField, options);

                var orderBranchId = new ExpressionFieldDefinition<EssalyOrder, ObjectId>(o => o.BranchId);

                var branchId = new ExpressionFieldDefinition<Branch, ObjectId>(b => b.Id);

                var branchResultField = new ExpressionFieldDefinition<EssalyOrder, EssalyOrderBranchData>(o => o.Branch).RenderField();

                var lookUpBranchStage = PipelineStageDefinitionBuilder.Lookup<EssalyOrder, Branch, BsonDocument>(repository.Database.GetCollection<Branch>(), orderBranchId, branchId, branchResultField);

                var unwindBranchStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, EssalyOrder>(branchResultField, options);

                IAggregateFluent<EssalyOrder> aggregate = repository.Orders
                    .Aggregate()
                    .Match(orderFilter)
                    .AppendStage(lookUpClientStage)
                    .AppendStage(unwindClientStage)
                    .AppendStage(lookUpBranchStage)
                    .AppendStage(unwindBranchStage);

                EssalyOrder order = await aggregate.FirstOrDefaultAsync();

                if (order == null || order.Branch?.EmployeeId == null || order.Client?.EssalyCustomerId == null || order.Branch?.EssalyVendor?.Id == null)
                {
                    return;
                }

                (bool result, int? receiptId) apiResponse = await createReceipt(order);

                if (!apiResponse.result || apiResponse.receiptId == null)
                {
                    return;
                }

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update.Set(o => o.EssalyReceiptId, apiResponse.receiptId);

                await repository.Orders.UpdateOneAsync(orderFilter, orderUpdate);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.EssalyService, ex, "Failed to send order receipt {0} to essaly", orderId);
            }
        }

        private async Task<(bool result, int? receiptId)> createReceipt(EssalyOrder order)
        {
            try
            {
                EssalyCreateReceipt model = new EssalyCreateReceipt()
                {
                    Params = new EssalyReceiptsParams()
                    {
                        Action = 2,
                        IsFromHumHum = true,
                        UserOs = order.Client.DeviceType.ToString().ToUpperInvariant(),
                        Receipts = new List<EssalyReceipt>()
                        {
                            new EssalyReceipt()
                            {
                                VendorId = int.Parse(order.Branch.EssalyVendor.Id),
                                CustomerId = order.Client.EssalyCustomerId.Value,
                                ReceiptNo = order.SerialNumber,
                                ReceiptDate = order.AcceptanceTime.Value.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier).ToString(Formats.Html5DateTime, CultureInfo.InvariantCulture),
                                Cashier = "HumHum",
                                Currency = 1,
                                Total = order.ProductsPrice,
                                Net = order.ProductsPrice,
                                Discount = 0,
                                Amount =  order.ProductsPrice,
                                Vat = order.ProductsPrice * 0.15M,
                                TotalAmount = order.ProductsPrice,
                                Gst = false,
                                PaymentType = order.PaymentMethod == null || order.PaymentMethod == PaymentMethod.Cash ? 1 : 2,
                                Mpm = "",
                                AmountPaid = order.ProductsPrice,
                                Change = 0,
                                Remark = "",
                                Payload = "",
                                Status = 1,
                                CreatedBy = 1,
                                ReceiptLines = order.Cart.Select(p => new EssalyReceiptProduct ()
                                {
                                    ReceiptId = order.Id.GetHashCode(),
                                    ProductId = p.ProductId.GetHashCode(),
                                    ProductName = order.Client.Language == Application.ArabicLanguage ? p.ArabicName : p.EnglishName,
                                    Price = p.Price,
                                    Gst = false,
                                    PromoType = 0,
                                    Discount = p.TotalPrice,
                                    Total = p.TotalPrice,
                                    Qty = p.Count,
                                    Amount = p.TotalPrice,
                                    Remark = "",
                                    Status = 1,
                                    CreatedBy = 1
                                }).ToList(),

                            }
                        },
                    },
                    TransId = 0,
                    UserId = 1,
                    Client = 1,
                    Version = "1"
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "receipt/create");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    logger.LogError(LoggingEvents.EssalyService, "Failed to create essaly clients");

                    return (false, null);
                }

                JObject createReceiptResponse = JObject.Parse(result.Value.response);

                bool? isSuccess = (bool?)(createReceiptResponse["success"] as JValue);

                if (isSuccess != true)
                {
                    return (false, null);
                }

                JObject responseData = createReceiptResponse["data"] as JObject;

                int receiptId = (int)(responseData["receiptId"] as JValue);

                return (true, receiptId);
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.EssalyService, ex, "Failed to create essaly receipt");
            }

            return (false, null);
        }

        private async Task<(HttpStatusCode statusCode, string response)?> performRequestAsync(string url, HttpMethod method, HttpContent content)
        {
            try
            {
                using var request = new HttpRequestMessage(method, url);

                request.Headers.TryAddWithoutValidation(name: "Authorization", value: config.AuthToken);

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
                logger.LogError(eventId: LoggingEvents.EssalyService, ex, "Failed essaly api call!");
            }

            return null;
        }
    }
}
