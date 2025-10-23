using HumHum.Backend.ApiModels.CITC;
using HumHum.Backend.ApiModels.CITC.Captains;
using HumHum.Backend.ApiModels.CITC.Orders;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using PhoneNumbers;
using System;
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
    public class CITCService
    {
        public const string AuthoritiesListEndpoint = "authorities-list";
        public const string CancellationReasonListEndpoint = "cancellation-reasons-list";
        public const string RegionsListEndpoint = "regions-list";
        public const string CategoriesListEndpoint = "categories-list";
        public const string IdentityTypesListEndpoint = "identity-types-list";
        public const string PaymentMethodsListEndpoint = "payment-methods-list";
        public const string CarTypesListEndpoint = "car-types-list";
        public const string CountriesListEndpoint = "countries-list";

        private static List<CITCDataItem> PaymentMethods;
        private static List<CITCDataItem> CancellationReasons;

        private readonly IOptions<MongoConnectionSettings> connectionSettings;
        private readonly IHttpClientFactory clientFactory;
        private readonly CITCConfig config;
        private readonly JsonSerializerSettings serializerSettings;
        private readonly ILogger<CITCService> logger;

        public CITCService(IOptions<MongoConnectionSettings> connectionSettings,
            IHttpClientFactory clientFactory,
            IOptions<CITCConfig> config,
            ILogger<CITCService> logger)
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

        public async Task Initialize()
        {
            try
            {
                CITCApiResponse<List<CITCDataItem>> paymentMethodsApiResponse = await LookupData(PaymentMethodsListEndpoint);

                if (paymentMethodsApiResponse.Status)
                {
                    PaymentMethods = paymentMethodsApiResponse.Data;
                }

                CITCApiResponse<List<CITCDataItem>> cancellationReasonsApiResponse = await LookupData(CancellationReasonListEndpoint);

                if (cancellationReasonsApiResponse.Status)
                {
                    CancellationReasons = cancellationReasonsApiResponse.Data;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.CITCService, ex, "Failed to initialize CITC service");
            }
        }

        public async Task<bool> CreateDriver(Captain captain)
        {
            try
            {
                PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

                PhoneNumber phoneNumber = phoneNumberUtil.Parse(captain.MobileNumber, null);

                string nationalMobileNumber = phoneNumberUtil.Format(phoneNumber, PhoneNumberFormat.NATIONAL);

                int formattedBirthdate = int.Parse(captain.Birthdate.Value.ToString("yyyyMMdd", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);

                CITCCaptainCreate model = new CITCCaptainCreate()
                {
                    Credential = new CITCCredential()
                    {
                        CompanyName = config.CompanyName,
                        Password = config.Password
                    },
                    Driver = new CITCCaptain()
                    {
                        IdentityTypeId = captain.CITCIdentityTypeId,
                        IdNumber = captain.IdNumber,
                        DateOfBirth = formattedBirthdate,
                        RegistrationDate = captain.RegistrationDate.ToString("o", CultureInfo.InvariantCulture),
                        Mobile = nationalMobileNumber,
                        RegionId = captain.CITCRegionId,
                        CityId = captain.CITCCityId,
                        CarTypeId = captain.CITCCarTypeId,
                        CarNumber = captain.CITCCarNumber,
                        VehicleSequenceNumber = captain.SequenceNumber
                    }
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "Driver/create");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    logger.LogError(LoggingEvents.CITCService, "Failed to create captain in CITC with id {0}", captain.Id);

                    return false;
                }

                CITCApiResponse<CITCSavedCaptain> savedCaptain = await JsonConvertUtils.DeserializeAsync<CITCApiResponse<CITCSavedCaptain>>(result.Value.response);

                if (savedCaptain.Data == null)
                {
                    return false;
                }

                FilterDefinition<Captain> captainFilter = Builders<Captain>.Filter.Eq(c => c.Id, captain.Id);

                UpdateDefinition<Captain> captainUpdate = Builders<Captain>.Update
                    .Set(c => c.CreatedAtCITCDate, DateTime.UtcNow)
                    .Set(c => c.CITCReferenceCode, savedCaptain.Data.ReferenceCode);

                MongoDatabaseRepository repository = new MongoDatabaseRepository(connectionSettings, logger);

                await repository.Captains.UpdateOneAsync(captainFilter, captainUpdate);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.CITCService, ex, "Failed to create captain in CITC with id {0}", captain.Id);
            }

            return false;
        }

        public async Task<bool> EditDriver(Captain captain)
        {
            try
            {
                PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

                PhoneNumber phoneNumber = phoneNumberUtil.Parse(captain.MobileNumber, null);

                string nationalMobileNumber = phoneNumberUtil.Format(phoneNumber, PhoneNumberFormat.NATIONAL);

                //CITC has bug in their API, it doesn't accept Gregorian birthdate and only Hijri birthdates are accepted, so convert to the UmAlQura calendar which is the official calendar in KSA
                UmAlQuraCalendar umAlQuraCalendar = new UmAlQuraCalendar();

                int year = umAlQuraCalendar.GetYear(captain.Birthdate.Value);
                int month = umAlQuraCalendar.GetMonth(captain.Birthdate.Value);
                int day = umAlQuraCalendar.GetDayOfMonth(captain.Birthdate.Value);

                int formattedBirthdate = int.Parse(string.Format(CultureInfo.InvariantCulture, "{0:D4}{1:D2}{2:D2}", year, month, day), CultureInfo.InvariantCulture);

                CITCCaptainUpdate model = new CITCCaptainUpdate()
                {
                    Credential = new CITCCredential()
                    {
                        CompanyName = config.CompanyName,
                        Password = config.Password
                    },
                    Driver = new CITCUpdatedCaptain()
                    {
                        ReferenceCode = captain.CITCReferenceCode,
                        IdentityTypeId = captain.CITCIdentityTypeId,
                        IdNumber = captain.IdNumber,
                        DateOfBirth = formattedBirthdate,
                        RegistrationDate = captain.RegistrationDate.ToString("o", CultureInfo.InvariantCulture),
                        Mobile = nationalMobileNumber,
                        RegionId = captain.CITCRegionId,
                        CityId = captain.CITCCityId,
                        CarTypeId = captain.CITCCarTypeId,
                        CarNumber = captain.CITCCarNumber,
                        VehicleSequenceNumber = captain.SequenceNumber
                    }
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "Driver/edit");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    logger.LogError(LoggingEvents.CITCService, "Failed to create captain in CITC with id {0}", captain.Id);

                    return false;
                }

                CITCApiResponse<CITCSavedCaptain> savedCaptain = await JsonConvertUtils.DeserializeAsync<CITCApiResponse<CITCSavedCaptain>>(result.Value.response);

                if (savedCaptain.Data == null)
                {
                    return false;
                }

                FilterDefinition<Captain> captainFilter = Builders<Captain>.Filter.Eq(c => c.Id, captain.Id);

                UpdateDefinition<Captain> captainUpdate = Builders<Captain>.Update
                    .Set(c => c.CreatedAtCITCDate, DateTime.UtcNow)
                    .Set(c => c.CITCReferenceCode, savedCaptain.Data.ReferenceCode);

                MongoDatabaseRepository repository = new MongoDatabaseRepository(connectionSettings, logger);

                await repository.Captains.UpdateOneAsync(captainFilter, captainUpdate);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.CITCService, ex, "Failed to create captain in CITC with id {0}", captain.Id);
            }

            return false;
        }

        public async Task<bool> CreateOrder(ObjectId orderId)
        {
            try
            {
                MongoDatabaseRepository repository = new MongoDatabaseRepository(connectionSettings, logger);

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

                var orderCaptainId = new ExpressionFieldDefinition<Order, ObjectId?>(o => o.CaptainId);

                var captainId = new ExpressionFieldDefinition<Captain, ObjectId>(c => c.Id);

                var orderCaptainResult = new ExpressionFieldDefinition<CITCOrderInfo, CITCCaptainInfo>(o => o.Captain).RenderField();

                var lookupCaptainStage = PipelineStageDefinitionBuilder.Lookup<Order, Captain, BsonDocument>(repository.Captains, orderCaptainId, captainId, orderCaptainResult);

                var unwindOptions = new AggregateUnwindOptions<CITCOrderInfo>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindCaptainStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, CITCOrderInfo>(orderCaptainResult);

                IAggregateFluent<CITCOrderInfo> aggregate = repository.Orders
                    .Aggregate()
                    .Match(orderFilter)
                    .AppendStage(lookupCaptainStage)
                    .AppendStage(unwindCaptainStage);

                var orderStoreId = new ExpressionFieldDefinition<CITCOrderInfo, ObjectId?>(o => o.StoreId);

                var storeId = new ExpressionFieldDefinition<Store, ObjectId>(s => s.Id);

                var orderStoreResult = new ExpressionFieldDefinition<CITCOrderInfo, CITCStoreInfo>(o => o.Store).RenderField();

                var lookupStoreStage = PipelineStageDefinitionBuilder.Lookup<CITCOrderInfo, Store, BsonDocument>(repository.Stores, orderStoreId, storeId, orderStoreResult);

                var unwindStoreStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, CITCOrderInfo>(orderStoreResult);

                aggregate = aggregate
                    .AppendStage(lookupStoreStage)
                    .AppendStage(unwindStoreStage);

                string renderedProjectMainCategory = """{ $project: { _id: 1, CaptainId: 1, Captain: 1, StoreId: 1, Store: 1, MainCategory: { $first: "$Store.Categories" }, SerialNumber: 1, PickUpLocation: 1, DropOffLocation: 1, StartTime: 1, ConfirmationTime: 1, AcceptanceTime: 1 } }""";

                PipelineStageDefinition<CITCOrderInfo, CITCOrderInfo> projectMainCategoryStage = new BsonDocumentPipelineStageDefinition<CITCOrderInfo, CITCOrderInfo>(
                    BsonDocument.Parse(renderedProjectMainCategory)
                );

                aggregate = aggregate.AppendStage(projectMainCategoryStage);

                var orderCategoryId = new ExpressionFieldDefinition<CITCOrderInfo, ObjectId>(o => o.MainCategory);

                var categoryId = new ExpressionFieldDefinition<StoreCategory, ObjectId>(sc => sc.Id);

                var orderCategoryResult = new ExpressionFieldDefinition<CITCOrderInfo, CITCStoreCategoryInfo>(o => o.StoreCategory).RenderField();

                var lookupStoreCategoryStage = PipelineStageDefinitionBuilder.Lookup<CITCOrderInfo, StoreCategory, BsonDocument>(repository.StoresCategories, orderCategoryId, categoryId, orderCategoryResult);

                var unwindStoreCategoryStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, CITCOrderInfo>(orderCategoryResult);

                aggregate = aggregate
                    .AppendStage(lookupStoreCategoryStage)
                    .AppendStage(unwindStoreCategoryStage);

                CITCOrderInfo order = await aggregate.FirstOrDefaultAsync();

                if (order == null || order.Captain == null || order.Store == null || string.IsNullOrWhiteSpace(order.StoreCategory?.CITCAuthorityId) || string.IsNullOrWhiteSpace(order.StoreCategory?.CITCCategoryId) || string.IsNullOrWhiteSpace(order.Captain.CITCReferenceCode))
                {
                    return false;
                }

                CITCCreateOrder model = new CITCCreateOrder()
                {
                    Credential = new CITCCredential()
                    {
                        CompanyName = config.CompanyName,
                        Password = config.Password
                    },
                    Order = new CITCOrder()
                    {
                        OrderNumber = order.SerialNumber.GetHashCode().ToString(CultureInfo.InvariantCulture),
                        AuthorityId = order.StoreCategory.CITCAuthorityId,
                        DeliveryTime = order.ConfirmationTime.Value.ToString("o", CultureInfo.InvariantCulture),
                        RegionId = order.Captain.CITCRegionId,
                        CityId = order.Captain.CITCCityId,
                        Coordinates = $"{order.DropOffLocation.Location.Coordinates.Latitude},{order.DropOffLocation.Location.Coordinates.Longitude}",
                        StoreName = order.PickUpLocation.Name,
                        StoreLocation = $"{order.PickUpLocation.Location.Coordinates.Latitude},{order.PickUpLocation.Location.Coordinates.Longitude}",
                        CategoryId = order.StoreCategory.CITCCategoryId,
                        OrderDate = order.ConfirmationTime.Value.ToString("o", CultureInfo.InvariantCulture)
                    }
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "Order/create");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    logger.LogError(LoggingEvents.CITCService, "Failed to create order in CITC with id {0}", order.Id);

                    return false;
                }

                CITCApiResponse<CITCSavedOrder> savedOrder = await JsonConvertUtils.DeserializeAsync<CITCApiResponse<CITCSavedOrder>>(result.Value.response);

                if (savedOrder.Data == null)
                {
                    return false;
                }

                CITCOrderData orderData = new CITCOrderData()
                {
                    CITCReferenceCode = savedOrder.Data.ReferenceCode,
                    CreatedAtDate = DateTime.UtcNow
                };

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.CITCOrderData, orderData);

                await repository.Orders.UpdateOneAsync(orderFilter, orderUpdate);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.CITCService, ex, "Failed to create order with id: {0}", orderId);
            }

            return false;
        }

        public async Task<bool> AcceptAndAssignDriverToOrder(ObjectId orderId)
        {
            bool acceptOrderResult = await acceptOrder(orderId);

            if (!acceptOrderResult)
            {
                return false;
            }

            bool assignDriverToOrderResult = await assignDriverToOrder(orderId);

            return assignDriverToOrderResult;
        }

        private async Task<bool> acceptOrder(ObjectId orderId)
        {
            try
            {
                MongoDatabaseRepository repository = new MongoDatabaseRepository(connectionSettings, logger);

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

                ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                    .Include(o => o.OrderStatus)
                    .Include(o => o.AcceptanceTime)
                    .Include(o => o.CITCOrderData);

                Order order = await repository.Orders.Find(orderFilter).Project<Order>(orderProjection).FirstOrDefaultAsync();

                if (order == null || order.OrderStatus != OrderStatus.Confirmed || order.CITCOrderData?.CITCReferenceCode == null)
                {
                    return false;
                }

                CITCAcceptOrder model = new CITCAcceptOrder()
                {
                    Credential = new CITCCredential()
                    {
                        CompanyName = config.CompanyName,
                        Password = config.Password
                    },
                    ReferenceCode = order.CITCOrderData.CITCReferenceCode,
                    AcceptanceDateTime = order.AcceptanceTime.Value.ToString("o", CultureInfo.InvariantCulture)
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "Order/accept");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    logger.LogError(LoggingEvents.CITCService, "Failed to accept order at CITC with id {0}", order.Id);

                    return false;
                }

                CITCApiResponse<bool?> savedOrder = await JsonConvertUtils.DeserializeAsync<CITCApiResponse<bool?>>(result.Value.response);

                if (savedOrder.Data != true)
                {
                    return false;
                }

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.CITCOrderData.AcceptedAtDate, DateTime.UtcNow);

                await repository.Orders.UpdateOneAsync(orderFilter, orderUpdate);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.CITCService, ex, "Failed to accept order with id: {0}", orderId);
            }

            return false;
        }

        private async Task<bool> assignDriverToOrder(ObjectId orderId)
        {
            try
            {
                MongoDatabaseRepository repository = new MongoDatabaseRepository(connectionSettings, logger);

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

                var orderCaptainId = new ExpressionFieldDefinition<Order, ObjectId?>(o => o.CaptainId);

                var captainId = new ExpressionFieldDefinition<Captain, ObjectId>(c => c.Id);

                var orderCaptainResultField = new ExpressionFieldDefinition<CITCOrderAssignInfo, CITCOrderAssignCaptainInfo>(o => o.Captain).RenderField();

                var lookupCaptainStage = PipelineStageDefinitionBuilder.Lookup<Order, Captain, BsonDocument>(repository.Captains, orderCaptainId, captainId, orderCaptainResultField);

                var unwindOptions = new AggregateUnwindOptions<CITCOrderAssignInfo>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindCaptainStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, CITCOrderAssignInfo>(orderCaptainResultField, unwindOptions);

                CITCOrderAssignInfo order = await repository.Orders
                    .Aggregate()
                    .Match(orderFilter)
                    .AppendStage(lookupCaptainStage)
                    .AppendStage(unwindCaptainStage)
                    .FirstOrDefaultAsync();

                if (order?.OrderStatus != OrderStatus.Confirmed || order?.CITCOrderData?.CITCReferenceCode == null || order?.Captain?.IdNumber == null)
                {
                    return false;
                }

                CITCAssignDriverToOrder model = new CITCAssignDriverToOrder()
                {
                    Credential = new CITCCredential()
                    {
                        CompanyName = config.CompanyName,
                        Password = config.Password
                    },
                    ReferenceCode = order.CITCOrderData.CITCReferenceCode,
                    IdNumber = order.Captain.IdNumber
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "Order/assign-driver-to-order");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    logger.LogError(LoggingEvents.CITCService, "Failed to assign driver to order at CITC with id {0}", order.Id);

                    return false;
                }

                CITCApiResponse<bool?> savedOrder = await JsonConvertUtils.DeserializeAsync<CITCApiResponse<bool?>>(result.Value.response);

                if (savedOrder.Data != true)
                {
                    return false;
                }

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.CITCOrderData.AssignedToDriverAtDate, DateTime.UtcNow);

                await repository.Orders.UpdateOneAsync(orderFilter, orderUpdate);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.CITCService, ex, "Failed to assign driver to order with id: {0}", orderId);
            }

            return false;
        }

        public async Task<bool> ExecuteOrder(ObjectId orderId)
        {
            try
            {
                MongoDatabaseRepository repository = new MongoDatabaseRepository(connectionSettings, logger);

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

                ProjectionDefinition<Order, CITCOrderExecuteInfo> orderProjection = Builders<Order>.Projection.As<CITCOrderExecuteInfo>();

                CITCOrderExecuteInfo order = await repository.Orders.Find(orderFilter).Project(orderProjection).FirstOrDefaultAsync();

                if (order == null || order.OrderStatus != OrderStatus.CaptainDroppedOff || order.CITCOrderData?.CITCReferenceCode == null)
                {
                    return false;
                }

                Func<CITCDataItem, bool> findPaymentMethod = order.PaymentMethod == null || order.PaymentMethod == PaymentMethod.Cash ? p => p.NameEn.Contains("cash", StringComparison.InvariantCultureIgnoreCase)
                : p => p.NameEn.Contains("electronic", StringComparison.InvariantCultureIgnoreCase);

                CITCDataItem paymentMethod = PaymentMethods?.FirstOrDefault(findPaymentMethod);

                if (paymentMethod == null)
                {
                    logger.LogError(LoggingEvents.CITCService, "Failed to find payment method for order with id: {0}", orderId);

                    return false;
                }

                CITCExecuteOrder model = new CITCExecuteOrder()
                {
                    Credential = new CITCCredential()
                    {
                        CompanyName = config.CompanyName,
                        Password = config.Password
                    },
                    OrderExecutionData = new CITCOrderExecutionData()
                    {
                        ReferenceCode = order.CITCOrderData.CITCReferenceCode,
                        ExecutionTime = order.DropOffTime.Value.ToString("o", CultureInfo.InvariantCulture),
                        PaymentMethodId = paymentMethod.Id,
                        Price = order.NetAmount
                    }
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "Order/execute");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    logger.LogError(LoggingEvents.CITCService, "Failed to execute order at CITC with id {0}", order.Id);

                    return false;
                }

                CITCApiResponse<bool?> savedOrder = await JsonConvertUtils.DeserializeAsync<CITCApiResponse<bool?>>(result.Value.response);

                if (savedOrder.Data != true)
                {
                    return false;
                }

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.CITCOrderData.ExecutedAtDate, DateTime.UtcNow);

                await repository.Orders.UpdateOneAsync(orderFilter, orderUpdate);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.CITCService, ex, "Failed to execute order with id: {0}", orderId);
            }

            return false;
        }

        public async Task<bool> CancelOrder(ObjectId orderId)
        {
            try
            {
                MongoDatabaseRepository repository = new MongoDatabaseRepository(connectionSettings, logger);

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

                ProjectionDefinition<Order, CITCCancelOrderInfo> orderProjection = Builders<Order>.Projection.As<CITCCancelOrderInfo>();

                CITCCancelOrderInfo order = await repository.Orders.Find(orderFilter).Project(orderProjection).FirstOrDefaultAsync();

                if (order == null || (order.OrderStatus != OrderStatus.CanceledByClient && order.OrderStatus != OrderStatus.CanceledByCaptain) || order.CITCOrderData?.CITCReferenceCode == null)
                {
                    return false;
                }

                if (CancellationReasons.Count < 1)
                {
                    CancellationReasons = (await LookupData(CancellationReasonListEndpoint)).Data;
                }

                Func<CITCDataItem, bool> findCancellationReason = order.OrderStatus == OrderStatus.CanceledByClient ? c => c.NameEn.Contains("customer", StringComparison.InvariantCultureIgnoreCase)
                : c => c.NameEn.Contains("application", StringComparison.InvariantCultureIgnoreCase);

                CITCDataItem cancellationReason = CancellationReasons?.FirstOrDefault(findCancellationReason);

                if (cancellationReason == null)
                {
                    logger.LogError(LoggingEvents.CITCService, "Failed to find cancellation reason for order with id: {0}", orderId);

                    return false;
                }

                CITCCancelOrder model = new CITCCancelOrder()
                {
                    Credential = new CITCCredential()
                    {
                        CompanyName = config.CompanyName,
                        Password = config.Password
                    },
                    ReferenceCode = order.CITCOrderData.CITCReferenceCode,
                    CancelationReasonId = cancellationReason.Id
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "Order/cancel");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    logger.LogError(LoggingEvents.CITCService, "Failed to cancel order at CITC with id {0}", order.Id);

                    return false;
                }

                CITCApiResponse<bool?> savedOrder = await JsonConvertUtils.DeserializeAsync<CITCApiResponse<bool?>>(result.Value.response);

                if (savedOrder.Data != true)
                {
                    return false;
                }

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.CITCOrderData.CancelledAtDate, DateTime.UtcNow);

                await repository.Orders.UpdateOneAsync(orderFilter, orderUpdate);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.CITCService, ex, "Failed to cancel order with id: {0}", orderId);
            }

            return false;
        }

        public async Task<CITCApiResponse<List<CITCDataItem>>> LookupCities(string regionId)
        {
            try
            {
                CITCLookupCities model = new CITCLookupCities()
                {
                    Credential = new CITCCredential()
                    {
                        CompanyName = config.CompanyName,
                        Password = config.Password
                    },
                    RegionId = regionId
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "Lookup/cities-list");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    logger.LogError(LoggingEvents.CITCService, "Failed to lookup CITC cities for region with id {0}", regionId);

                    return null;
                }

                return await JsonConvertUtils.DeserializeAsync<CITCApiResponse<List<CITCDataItem>>>(result.Value.response);
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.CITCService, ex, "Failed to lookup CITC cities for region with id {0}", regionId);
            }

            return null;
        }

        public async Task<CITCApiResponse<List<CITCDataItem>>> LookupData(string endpoint)
        {
            try
            {
                CITCCredential credential = new CITCCredential()
                {
                    CompanyName = config.CompanyName,
                    Password = config.Password
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, $"Lookup/{endpoint}");

                string json = await JsonConvertUtils.SerializeAsync(credential, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    logger.LogError(LoggingEvents.CITCService, "Failed to lookup CITC data at endpoint {0}", endpoint);

                    return null;
                }

                return await JsonConvertUtils.DeserializeAsync<CITCApiResponse<List<CITCDataItem>>>(result.Value.response);
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.CITCService, ex, "Failed to lookup CITC data at endpoint {0}", endpoint);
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

                using var client = clientFactory.CreateClient();

                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead);
                string serverResponse = await response.Content.ReadAsStringAsync();

                bool result = response.IsSuccessStatusCode;

                return new(response.StatusCode, serverResponse);
            }
            catch (Exception ex)
            {
                logger.LogError(eventId: LoggingEvents.CITCService, ex, "Failed CITC api call!");
            }

            return null;
        }
    }
}
