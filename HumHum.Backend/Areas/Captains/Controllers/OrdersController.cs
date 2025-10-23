using Hangfire;
using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Captains.Orders;
using HumHum.Backend.ApiModels.Clients.Orders;
using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.Areas.Clients;
using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.Services;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Shared.Captains;
using HumHum.Backend.ViewModels.Shared.Stores;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.GeoJsonObjectModel;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Captains.Controllers
{
    [Area("Captains")]
    [Authorize(AuthenticationSchemes = Global.CaptainsScheme, Policy = Global.CaptainPolicy, Roles = Global.CaptainRole)]
    public class OrdersController : Controller
    {
        private readonly IDatabaseRepository<Captain> captainsRepository;
        private readonly IDatabaseRepository<Order> ordersRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public OrdersController(IDatabaseRepository<Captain> captainsRepository, IDatabaseRepository<Order> ordersRepository,
            IAccountService accountService, IStringLocalizer<SharedResource> localizer)
        {
            this.captainsRepository = captainsRepository;
            this.ordersRepository = ordersRepository;
            this.accountService = accountService;
            this.localizer = localizer;
        }

        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetHeatmap([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromServices] IComplexQueriesRepository complexRepository,
            [Range(-90d, 90d)] double latitude, [Range(-180d, 180d)] double longitude, int page = 1)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            GeoJsonPoint<GeoJson2DGeographicCoordinates> captainLocation = new(new(longitude: longitude, latitude: latitude));

            List<GeoJsonPoint<GeoJson2DGeographicCoordinates>> heatmap = await complexRepository.GetHeatmapAsync(captainLocation);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                ArrayData = heatmap
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        public async Task<ApiResponse> UpdateLocation([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] UpdateLocationModel model,
            [FromServices] IOrdersTransactionalRepository transactionalRepository,
            [FromServices] INotificationService notificationService,
            [FromServices] GrubtechApiService grubtechApiService,
            [FromServices] ILogger<OrdersController> logger)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> captainFilter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(captainFilter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return apiResponse;
            }

            GeoJsonPoint<GeoJson2DGeographicCoordinates> captainLocation =
                new(new(longitude: model.Longitude, latitude: model.Latitude));

            DatabaseOperationResult operationResult;

            if (captain.CurrentOrders.Count == 0)
            {
                captainFilter = c => c.Id == captain.Id;

                UpdateDefinition<Captain> captainUpdate = Builders<Captain>.Update
                    .Set(c => c.Location, captainLocation)
                    .Set(c => c.LastLocationUpdate, DateTime.UtcNow);

                operationResult = await captainsRepository.UpdateOneAsync(captainFilter, captainUpdate);
            }
            else
            {
                operationResult = await transactionalRepository.UpdateCaptainLocation(captain.Id, captain.CurrentOrders, model);
            }

            /*            if (!operationResult.Result)
                        {
                            apiResponse = new ApiResponse()
                            {
                                Error = true,
                                Code = ApiCodes.UnknownError,
                                Messages = new List<string>() { localizer["errorGeneral"].Value }
                            };

                            return apiResponse;
                        }*/

            if (operationResult.Data != null)
            {
                List<OrderClientInfo> orderClientsInfo = operationResult.Data as List<OrderClientInfo>;

                foreach (OrderClientInfo orderWithClient in orderClientsInfo)
                {
                    if (orderWithClient.Client.EnableNotifications && orderWithClient.Client.Uid != null
                        && !string.IsNullOrWhiteSpace(orderWithClient.Client.Token))
                    {
                        Dictionary<string, string> dataPayload = new Dictionary<string, string>
                        {
                            { Notifications.Event, Notifications.ClientCaptainLocationUpdated },
                            { Notifications.Data, await JsonConvertUtils.SerializeAsync(captainLocation) },
                            { Notifications.Uid, orderWithClient.Client.Uid.ToString() },
                        };

                        BackgroundJob.Enqueue(() => notificationService.NotifyClientAsync(null, dataPayload, orderWithClient.Client.Token, null));
                    }

                    DateTime arrivalTime = DateTime.UtcNow;

                    List<ObjectId> toBeUpdatedOrders = new List<ObjectId>();

                    if (orderWithClient.ArrivedAtStoreTime == null
                        && GeoUtils.GetDirectDistanceAsync(captainLocation, orderWithClient.PickUpLocation.Location, logger) <= 50)
                    {
                        toBeUpdatedOrders.Add(orderWithClient.Id);

                        BackgroundJob.Enqueue(() => grubtechApiService.DriverArrivedAtStore(orderWithClient.Id, arrivalTime));
                    }

                    if (toBeUpdatedOrders.Any())
                    {
                        FieldDefinition<Order, ObjectId> orderIdField = new ExpressionFieldDefinition<Order, ObjectId>(o => o.Id);

                        FilterDefinition<Order> ordersFilter = Builders<Order>.Filter.In(orderIdField, toBeUpdatedOrders);

                        UpdateDefinition<Order> ordersUpdate = Builders<Order>.Update.Set(c => c.ArrivedAtStoreTime, arrivalTime);

                        await ordersRepository.UpdateManyAsync(ordersFilter, ordersUpdate);
                    }
                }
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success
            };

            return apiResponse;
        }

        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetNewOrders([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromServices] IComplexQueriesRepository complexRepository,
            [FromServices] IRedisStorageRepository settingsRepository,
            [FromServices] ILogger<OrdersController> logger,
            [Range(-90d, 90d)] double latitude, [Range(-180d, 180d)] double longitude, int page = 1)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            FilterDefinition<Order> orderFilter = Builders<Order>.Filter
                .Where(o => o.OrderStatus == OrderStatus.Confirmed && o.CaptainId == null
                    && o.OrderDispatch != null && o.OrderDispatch.Captains.Any(c => c.Id == captain.Id));

            (long count, IReadOnlyList<CaptainNewOrderSummary> documents) orders = await complexRepository
                .GetCaptainNewOrdersAsync(page, Application.DefaultApiPageSize, orderFilter);

            GeoJsonPoint<GeoJson2DGeographicCoordinates> start = new(new(longitude: longitude, latitude: latitude));

            await Task.Run(() =>
            {
                foreach (CaptainNewOrderSummary order in orders.documents)
                {
                    order.CaptainDistance = GeoUtils.GetDirectDistanceAsync(start, order.PickUpLocation.Location, logger) ?? 0;
                    order.IsTransferredOrder = order.OrderDispatch?.Transfers?.Any(c => c.CaptainId == captain.Id) == true;
                }
            });

            int pages = (int)(((orders.count - 1) / Application.DefaultApiPageSize) + 1);

            int currentPage = page > pages ? pages : page;

            PaginationModel<CaptainNewOrderSummary> model = new PaginationModel<CaptainNewOrderSummary>(currentPage,
                Application.DefaultApiPageSize, orders.count, orders.documents);

            string exceededLimit;

            if (captain.HasSalary)
            {
                exceededLimit = null;
            }
            else
            {
                decimal feesLimit = await settingsRepository.GetDecimalAsync(nameof(SettingsViewModel.CaptainFeesLimit)) ?? 50M;

                decimal negativeFeesLimit = -1M * Math.Abs(feesLimit);

                if (captain.Wallet <= negativeFeesLimit)
                {
                    exceededLimit = string.Format(localizer["errorCaptainReachedFeesLimit"], Math.Abs(captain.Wallet));
                }
                else
                {
                    exceededLimit = null;
                }
            }

            apiResponse = new ApiResponse()
            {
                Code = ApiCodes.Success,
                Data = model,
                Values = new Dictionary<string, object>
                {
                    { Parameters.ExceededWalletLimit, exceededLimit }
                }
            };

            return new JsonResult(apiResponse);
        }

        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetOngoingOrders([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromServices] IRedisStorageRepository settingsRepository,
            int page = 1)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            Expression<Func<Order, bool>> orderFilter = o => o.CaptainId == captain.Id
                && (o.OrderStatus == OrderStatus.AcceptedByCaptain || o.OrderStatus == OrderStatus.CaptainPickedUp);

            ProjectionDefinition<Order, CaptainOrderSummary> projection = Builders<Order>.Projection.As<CaptainOrderSummary>();

            (long count, IReadOnlyList<CaptainOrderSummary> documents) orders = await ordersRepository
                .GetManyAsync(page, Application.DefaultApiPageSize, orderFilter, projection);

            int pages = (int)(((orders.count - 1) / Application.DefaultApiPageSize) + 1);

            int currentPage = page > pages ? pages : page;

            PaginationModel<CaptainOrderSummary> model = new PaginationModel<CaptainOrderSummary>(currentPage,
                Application.DefaultApiPageSize, orders.count, orders.documents);

            string exceededLimit;

            if (captain.HasSalary)
            {
                exceededLimit = null;
            }
            else
            {
                decimal feesLimit = await settingsRepository.GetDecimalAsync(nameof(SettingsViewModel.CaptainFeesLimit)) ?? 50M;

                decimal negativeFeesLimit = -1M * Math.Abs(feesLimit);

                if (captain.Wallet <= negativeFeesLimit)
                {
                    exceededLimit = string.Format(localizer["errorCaptainReachedFeesLimit"], Math.Abs(captain.Wallet));
                }
                else
                {
                    exceededLimit = null;
                }
            }

            apiResponse = new ApiResponse()
            {
                Code = ApiCodes.Success,
                Data = model,
                Values = new Dictionary<string, object>
                {
                    { Parameters.ExceededWalletLimit, exceededLimit }
                }
            };

            return new JsonResult(apiResponse);
        }

        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetPreviousOrder([FromHeader(Name = Application.UidHeader)] string Uid, int page = 1)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            Expression<Func<Order, bool>> orderFilter = o => o.CaptainId == captain.Id && (o.OrderStatus == OrderStatus.CaptainDroppedOff
                || o.OrderStatus == OrderStatus.CanceledByClient || o.OrderStatus == OrderStatus.CanceledByCaptain);

            ProjectionDefinition<Order, CaptainOrderSummary> projection = Builders<Order>.Projection.As<CaptainOrderSummary>();

            (long count, IReadOnlyList<CaptainOrderSummary> documents) orders = await ordersRepository
                .GetManyAsync(page, Application.DefaultApiPageSize, orderFilter, projection);

            int pages = (int)(((orders.count - 1) / Application.DefaultApiPageSize) + 1);

            int currentPage = page > pages ? pages : page;

            PaginationModel<CaptainOrderSummary> model = new PaginationModel<CaptainOrderSummary>(currentPage,
                Application.DefaultApiPageSize, orders.count, orders.documents);

            apiResponse = new ApiResponse()
            {
                Code = ApiCodes.Success,
                Data = model
            };

            return new JsonResult(apiResponse);
        }

        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetOrderDetails([FromHeader(Name = Application.UidHeader)] string Uid,
            [DatabaseObjectId(true)] string OrderId, [FromServices] IDatabaseRepository<Store> storesRepository)
        {
            ApiResponse apiResponse;

            if (!ModelState.IsValid)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new List<string>() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId orderObjectId = new ObjectId(OrderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            CaptainOrderDetails orderDetails = await ordersRepository
                .GetOneJoinedAsync<Client, ObjectId, CaptainOrderDetails>(orderFilter, o => o.ClientId, c => c.Id,
                    (o, c) => new CaptainOrderDetails()
                    {
                        Id = o.Id,
                        //ClientId = c.Id,
                        Client = new UserDetails()
                        {
                            Id = c.Id,
                            Name = c.Name,
                            MobileNumber = c.MobileNumber,
                            OrdersCount = c.OrdersCount,
                            Rating = c.Rating,
                            ProfilePhoto = c.ProfilePhoto,
                        },
                        CaptainId = o.CaptainId,
                        StoreId = o.StoreId,
                        EmployeeId = o.EmployeeId,
                        SerialNumber = o.SerialNumber,
                        OrderType = o.OrderType,
                        Products = o.Products,
                        Cart = o.Cart,
                        Note = o.Note,
                        ProductsPrice = o.ProductsPrice,
                        CaptainPayment = o.CaptainPayment,
                        Coupon = o.Coupon,
                        Offer = o.Offer,
                        Wallet = o.Wallet,
                        NetAmount = o.NetAmount,
                        Distance = o.Distance,
                        Route = o.Route,
                        PickUpLocation = o.PickUpLocation,
                        DropOffLocation = o.DropOffLocation,
                        OrderStatus = o.OrderStatus,
                        PaymentMethod = o.PaymentMethod,
                        Invoices = o.Invoices
                    });

            if (orderDetails == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new List<string>() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (orderDetails.CaptainId != null && orderDetails.CaptainId != captain.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new List<string>() { localizer["errorOtherCaptainOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (orderDetails.StoreId != null && orderDetails.EmployeeId != null)
            {
                Expression<Func<Store, bool>> storeFilter = s => s.Id == orderDetails.StoreId.Value;

                StorePaymentInfo store = await storesRepository.GetOneJoinedAsync<Branch, ObjectId, StorePaymentInfo>(storeFilter, s => s.Id, b => b.StoreId, (s, b) => new StorePaymentInfo()
                {
                    Id = s.Id,
                    Branch = new BranchWithEmployee()
                    {
                        Id = b.Id,
                        EmployeeId = b.EmployeeId
                    },
                    IsCashOnly = s.IsCashOnly
                });

                if (store != null && !store.IsCashOnly && store.Branch?.EmployeeId != null)
                {
                    orderDetails.PayToStore = false;
                }
                else
                {
                    orderDetails.PayToStore = true;
                }
            }
            else
            {
                orderDetails.PayToStore = true;
            }

            orderDetails.CollectPaymentFromClient = (orderDetails.PaymentMethod == null || orderDetails.PaymentMethod == PaymentMethod.Cash) && orderDetails.NetAmount > 0;

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = orderDetails
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> AcceptOrder([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromForm][DatabaseObjectId(true)] string OrderId, [FromServices] IDatabaseRepository<Client> clientsRepository,
            [FromServices] IRedisStorageRepository settingsRepository,
            [FromServices] IOrdersTransactionalRepository transactionalRepository,
            [FromServices] TransportGeneralAuthorityService tgaService,
            [FromServices] CITCService citcService,
            [FromServices] EssalyService essalyService,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer,
            [FromServices] INotificationStorageService notificationStorage,
            [FromServices] INotificationService notificationService,
            [FromServices] GrubtechApiService grubtechApiService,
            [FromServices] IDatabaseRepository<Employee> employeesRepository,
            [FromServices] ILogger<OrdersController> logger)
        {
            ApiResponse apiResponse;

            if (!ModelState.IsValid)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new List<string>() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> captainFilter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(captainFilter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            if (captain.IsFreezed)
            {
                string errorMessage = string.Format(localizer["errorReachedFeesLimit"], Math.Abs(captain.Wallet));

                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.CaptainReachedWalletLimit,
                    Messages = new() { errorMessage }
                };

                return new JsonResult(apiResponse);
            }

            if (captain.CurrentOrders.Count > 1)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OngoingOrder,
                    Messages = new() { localizer["errorOngoingOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (!captain.HasSalary)
            {
                decimal feesLimit = await settingsRepository.GetDecimalAsync(nameof(SettingsViewModel.CaptainFeesLimit)) ?? 50M;

                decimal negativeFeesLimit = -1M * Math.Abs(feesLimit);

                if (captain.Wallet <= negativeFeesLimit)
                {
                    string errorMessage = string.Format(localizer["errorReachedFeesLimit"], Math.Abs(captain.Wallet));

                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.CaptainReachedWalletLimit,
                        Messages = new() { errorMessage }
                    };

                    return new JsonResult(apiResponse);
                }
            }

            ObjectId orderObjectId = new ObjectId(OrderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                .Include(o => o.ClientId)
                .Include(o => o.CaptainId)
                .Include(o => o.EmployeeId)
                .Include(o => o.OrderType)
                .Include(o => o.Products)
                .Include(o => o.PickUpLocation)
                .Include(o => o.DropOffLocation)
                .Include(o => o.Products)
                .Include(o => o.OrderStatus)
                .Include(o => o.OrderDispatch)
                .Include(o => o.OrdersReceivingPlatform);

            Order order = await ordersRepository.GetOneAsync(orderFilter, orderProjection);

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.CaptainId != null && order.CaptainId != captain.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherCaptainOrder,
                    Messages = new() { localizer["errorOtherCaptainOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.OrderStatus != OrderStatus.Confirmed)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[Order.GetOrderStatusDescription(order.OrderStatus)] }
                };

                return new JsonResult(apiResponse);
            }

            if (captain.CurrentOrders.Count == 1)
            {
                IDictionary<StackExchange.Redis.RedisKey, StackExchange.Redis.RedisValue> searchDistanceSettingsValues = await settingsRepository
                    .GetRedisValuesAsync(nameof(SettingsViewModel.NearbyPickUpSearchDistance), nameof(SettingsViewModel.NearbyDropOffSearchDistance));

                int nearbyPickUpSearchDistance = (int)searchDistanceSettingsValues[nameof(SettingsViewModel.NearbyPickUpSearchDistance)].GetValueOrDefault(500);

                int nearbyDropOffSearchDistance = (int)searchDistanceSettingsValues[nameof(SettingsViewModel.NearbyDropOffSearchDistance)].GetValueOrDefault(1000);

                FilterDefinition<Order> firstOrderFilter = Builders<Order>.Filter.Eq(o => o.Id, captain.CurrentOrders.First());

                ProjectionDefinition<Order, CaptainOrder> firstOrderProjection = Builders<Order>.Projection.As<CaptainOrder>();

                CaptainOrder firstOrder = await ordersRepository.GetOneAsAsync(firstOrderFilter, firstOrderProjection);

                CaptainOrder secondOrder = new CaptainOrder()
                {
                    Id = order.Id,
                    PickUpLocation = order.PickUpLocation,
                    DropOffLocation = order.DropOffLocation,
                    OrderStatus = order.OrderStatus
                };

                bool isQualifiedAlternativeCaptain = GeoUtils.IsQualifiedAlternativeCaptain(firstOrder, secondOrder, nearbyPickUpSearchDistance, nearbyDropOffSearchDistance, logger);

                if (!isQualifiedAlternativeCaptain)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.OngoingOrder,
                        Messages = new() { localizer["errorOngoingOrder"] }
                    };

                    return new JsonResult(apiResponse);
                }
            }

            Expression<Func<Client, bool>> clientFilter = c => c.Id == order.ClientId;

            ProjectionDefinition<Client, AccountNotificationInfo> clientProjection = Builders<Client>.Projection
                .As<AccountNotificationInfo>();

            AccountNotificationInfo clientInfo = await clientsRepository.GetOneAsAsync(clientFilter, clientProjection);

            if (clientInfo == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.ClientNotFound,
                    Messages = new() { localizer["errorClientNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            string welcomeMessageText = string.Format(localizer["chatWelcomeMessage"], captain.Name);

            if (order.OrderType != OrderType.HasCart)
            {
                welcomeMessageText += $"{Environment.NewLine}{localizer["yourOrder"]}{Environment.NewLine}{order.Products}";
            }

            OrderChatMessage welcomeMessage = new OrderChatMessage()
            {
                Id = ObjectId.GenerateNewId(),
                UserId = captain.Id,
                OrderId = order.Id,
                AccountType = AccountType.Captain,
                Message = welcomeMessageText,
                MessageType = MessageType.Text,
                SendTime = DateTime.UtcNow,
            };

            List<OrderChatMessage> messages = new List<OrderChatMessage>()
            {
                welcomeMessage
            };

            DatabaseOperationResult operation = await transactionalRepository.CaptainAcceptOrder(order, captain, messages);

            bool isSuccess = operation.Result;

            if (!isSuccess)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            StackExchange.Redis.RedisKey[] settingsKeys = new StackExchange.Redis.RedisKey[]
            {
                nameof(SettingsViewModel.AllowSendingOrdersDataToTGA),
                nameof(SettingsViewModel.AllowSendingOrdersToCITC)
            };

            IDictionary<StackExchange.Redis.RedisKey, StackExchange.Redis.RedisValue> settingsValues = await settingsRepository.GetRedisValuesAsync(settingsKeys);

            bool sendOrderToTga = captain.SentDataToTGA && (bool)settingsValues[nameof(SettingsViewModel.AllowSendingOrdersDataToTGA)].GetValueOrDefault(false);

            if (sendOrderToTga)
            {
                BackgroundJob.Enqueue(() => tgaService.RegisterOrder(order, captain));
            }

            bool sendOrderToCITC = !string.IsNullOrWhiteSpace(captain.CITCReferenceCode) && (bool)settingsValues[nameof(SettingsViewModel.AllowSendingOrdersToCITC)].GetValueOrDefault(false);

            if (sendOrderToCITC)
            {
                BackgroundJob.Enqueue(() => citcService.AcceptAndAssignDriverToOrder(order.Id));
            }

            if (order.EmployeeId != null)
            {
                BackgroundJob.Enqueue(() => essalyService.SendOrderToEssaly(order.Id));
            }

            RecurringJobUtils.DeleteRecurringJob(order.Id.ToString(), logger);

            if (clientInfo?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.CaptainAcceptedOrderEvent },
                    { Notifications.Data, order.Id.ToString() },
                    { Notifications.Uid, clientInfo.Uid.ToString() }
                };

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = backgroundServicesLocalizer["appName"],
                    EnglishTitle = backgroundServicesLocalizer["appName"],
                    ArabicMessage = string.Format(backgroundServicesLocalizer["acceptedOrderAr"], captain.Name),
                    EnglishMessage = string.Format(backgroundServicesLocalizer["acceptedOrderEn"], captain.Name),
                    Link = null,
                    Data = dataPayload,
                    IsRead = false,
                    Time = DateTime.UtcNow
                };

                BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToClient(clientInfo.Id, appNotification));

                if (!string.IsNullOrWhiteSpace(clientInfo?.Token))
                {
                    NotificationPayload notificationPayload;

                    if (clientInfo.Language == Application.EnglishLanguage)
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = appNotification.EnglishTitle,
                            Body = appNotification.EnglishMessage,
                            Sound = Notifications.SoundFileName,
                        };
                    }
                    else
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = appNotification.ArabicTitle,
                            Body = appNotification.ArabicMessage,
                            Sound = Notifications.SoundFileName,
                        };
                    }

                    BackgroundJob.Enqueue(() => notificationService.NotifyClientAsync(notificationPayload, dataPayload, clientInfo.Token, null));
                }
            }

            if (order.OrdersReceivingPlatform == BranchOrdersReceivingPlatform.Grubtech)
            {
                DateTime acceptanceTime = (operation.Data as AcceptedOrderModel)?.Order?.AcceptanceTime ?? DateTime.UtcNow;

                BackgroundJob.Enqueue(() => grubtechApiService.DriverAssignedToOrder(order.Id, captain, acceptanceTime));
            }

            if (order.EmployeeId != null && order.OrdersReceivingPlatform == BranchOrdersReceivingPlatform.HumHumPartnersApp)
            {
                Expression<Func<Employee, bool>> employeeFilter = e => e.Id == order.EmployeeId;

                ProjectionDefinition<Employee, AccountNotificationInfo> employeeProjection = Builders<Employee>.Projection
                    .As<AccountNotificationInfo>();

                AccountNotificationInfo employeeInfo = await employeesRepository.GetOneAsAsync(employeeFilter, employeeProjection);

                if (!string.IsNullOrWhiteSpace(employeeInfo?.Token))
                {
                    NotificationPayload notificationPayload;

                    if (employeeInfo.Language == Application.EnglishLanguage)
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = localizer["appName"],
                            Body = backgroundServicesLocalizer["newOrderEn"],
                            Sound = Notifications.NewOrdersSoundFileName,
                        };
                    }
                    else
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = localizer["appName"],
                            Body = backgroundServicesLocalizer["newOrderAr"],
                            Sound = Notifications.NewOrdersSoundFileName,
                        };
                    }

                    Dictionary<string, string> dataPayload = new Dictionary<string, string>
                    {
                        { Notifications.Event, Notifications.CaptainAcceptedOrderEvent },
                        { Notifications.Data, order.Id.ToString() },
                        { Notifications.Uid, employeeInfo.Uid.ToString() }
                    };

                    BackgroundJob.Enqueue(() => notificationService.NotifyEmployeeAsync(notificationPayload, dataPayload, employeeInfo.Token, null));
                }
            }

            List<string> dispatchCaptains = order.OrderDispatch.Captains.Where(c => c.Id != captain.Id).Select(c => c.Token).ToList();

            if (dispatchCaptains.Any())
            {
                //Hide order from captains
                Dictionary<string, string> captainsDataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.CaptainAcceptedOrderEvent },
                    { Notifications.Data, order.Id.ToString() },
                };

                BackgroundJob.Enqueue(() => notificationService.NotifyCaptainsAsync(null, captainsDataPayload, dispatchCaptains, null, null));
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = operation.Data
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> SendChatImageMessage([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromForm][DatabaseObjectId(true)] string OrderId,
            [FromForm][Required(ErrorMessage = "errorImageRequired")] IFormFile image,
            [FromServices] IDatabaseRepository<Captain> captainsRepository,
            [FromServices] IAccountService accountService,
            [FromServices] IStringLocalizer<SharedResource> localizer,
            [FromServices] IServiceProvider serviceProvider)
        {
            ApiResponse apiResponse;

            if (!ModelState.IsValid || image == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new List<string>() { localizer["errorInvalidInput"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId orderObjectId = new ObjectId(OrderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            ProjectionDefinition<Order> projection = Builders<Order>.Projection
                .Include(o => o.ClientId)
                .Include(o => o.CaptainId)
                .Include(o => o.OrderStatus);

            var ordersRepository = serviceProvider.GetService<IDatabaseRepository<Order>>();

            Order order = await ordersRepository.GetOneAsync(orderFilter, projection);

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.CaptainId != captain.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherCaptainOrder,
                    Messages = new() { localizer["errorOtherCaptainOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.OrderStatus != OrderStatus.AcceptedByCaptain && order.OrderStatus != OrderStatus.CaptainPickedUp)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[Order.GetOrderStatusDescription(order.OrderStatus)] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId messageId = ObjectId.GenerateNewId();

            IFilesService filesService = serviceProvider.GetService<IFilesService>();

            string fileName = filesService.CreateFileName(messageId.ToString(), image);

            IStorageService storageService = serviceProvider.GetService<IStorageService>();

            (bool result, string url) uploadResult = await storageService
                .StoreFileAsync(storageService.GetConfiguration().OrdersContainer, fileName, image);

            if (!uploadResult.result)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UploadError,
                    Messages = new() { localizer["errorUploadImage"] }
                };

                return new JsonResult(apiResponse);
            }

            Expression<Func<OrderChat, bool>> orderChatFilter = o => o.OrderId == order.Id
                && o.ClientId == order.ClientId && o.CaptainId == order.CaptainId;

            OrderChatMessage chatMessage = new OrderChatMessage()
            {
                Id = messageId,
                UserId = captain.Id,
                OrderId = order.Id,
                AccountType = AccountType.Captain,
                Message = uploadResult.url,
                MessageType = MessageType.Image,
                SendTime = DateTime.UtcNow
            };

            UpdateDefinition<OrderChat> orderChatUpdate = Builders<OrderChat>.Update
                .Push(o => o.Messages, chatMessage);

            var ordersChatsRepository = serviceProvider.GetService<IDatabaseRepository<OrderChat>>();

            DatabaseOperationResult operationResult = await ordersChatsRepository.UpdateOneAsync(orderChatFilter, orderChatUpdate);

            if (operationResult.Result != true || operationResult.IsModified != true)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Data = localizer["errorGeneral"]
                };

                return new JsonResult(apiResponse);
            }

            try
            {
                var clientsHub = serviceProvider.GetService<IHubContext<ClientsChatHub>>();

                await clientsHub.Clients.User(order.ClientId.ToString()).SendAsync("NewMessage", chatMessage);
            }
            catch
            {

            }

            Expression<Func<Client, bool>> clientFilter = c => c.Id == order.ClientId && c.Token != null;

            ProjectionDefinition<Client> clientProjection = Builders<Client>.Projection
                .Include(c => c.Uid)
                .Include(c => c.Token)
                .Include(c => c.Language)
                .Include(c => c.EnableNotifications);

            var clientsRepository = serviceProvider.GetService<IDatabaseRepository<Client>>();

            Client client = await clientsRepository.GetOneAsync(clientFilter);

            if (client?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.ClientNewOrderChatMessageEvent },
                    { Notifications.Data, await JsonConvertUtils.SerializeAsync(chatMessage) },
                    { Notifications.Uid, client.Uid.ToString() }
                };

                var backgroundServiceLocalizer = serviceProvider.GetService<IStringLocalizer<BackgroundServicesResources>>();

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = backgroundServiceLocalizer["appName"],
                    EnglishTitle = backgroundServiceLocalizer["appName"],
                    ArabicMessage = string.Format(backgroundServiceLocalizer["newClientMessageAr"], captain.Name),
                    EnglishMessage = string.Format(backgroundServiceLocalizer["newClientMessageEn"], captain.Name),
                    Link = null,
                    Data = dataPayload,
                    IsRead = false,
                    Time = DateTime.UtcNow
                };

                var notificationStorage = serviceProvider.GetService<INotificationStorageService>();

                BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToClient(client.Id, appNotification));

                if (!string.IsNullOrWhiteSpace(client?.Token))
                {
                    NotificationPayload notificationPayload;

                    if (client.Language == Application.EnglishLanguage)
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = appNotification.EnglishTitle,
                            Body = appNotification.EnglishMessage,
                            Sound = Notifications.SoundFileName,
                        };
                    }
                    else
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = appNotification.ArabicTitle,
                            Body = appNotification.ArabicMessage,
                            Sound = Notifications.SoundFileName,
                        };
                    }

                    var notificationService = serviceProvider.GetService<INotificationService>();

                    BackgroundJob.Enqueue(() => notificationService.NotifyClientAsync(notificationPayload, dataPayload, client.Token, null));
                }
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = chatMessage
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> PickUpOrder([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromForm] PickUpOrderModel Model,
            [FromServices] IDatabaseRepository<Client> clientsRepository,
            [FromServices] IFilesService filesService,
            [FromServices] IStorageService storageService,
            [FromServices] IFeesCalculator fareCalculator,
            [FromServices] IOrdersTransactionalRepository transactionalRepository,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer,
            [FromServices] INotificationStorageService notificationStorage,
            [FromServices] INotificationService notificationService,
            [FromServices] GrubtechApiService grubtechApiService,
            [FromServices] IDatabaseRepository<Employee> employeesRepository)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> captainFilter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(captainFilter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId orderObjectId = new ObjectId(Model.OrderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                .Include(o => o.ClientId)
                .Include(o => o.CaptainId)
                .Include(o => o.EmployeeId)
                .Include(o => o.SerialNumber)
                .Include(o => o.Cart)
                .Include(o => o.ProductsPrice)
                .Include(o => o.DeliveryPrice)
                .Include(o => o.CaptainDeliveryPrice)
                .Include(o => o.Coupon)
                .Include(o => o.Offer)
                .Include(o => o.Wallet)
                .Include(o => o.NetAmount)
                .Include(o => o.OrderStatus)
                .Include(o => o.PaymentMethod)
                .Include(o => o.Invoices)
                .Include(o => o.OrdersReceivingPlatform);

            Order order = await ordersRepository.GetOneAsync(orderFilter, orderProjection);

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.CaptainId != captain.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherCaptainOrder,
                    Messages = new() { localizer["errorOtherCaptainOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.OrderStatus != OrderStatus.AcceptedByCaptain && order.OrderStatus != OrderStatus.CaptainPickedUp)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[Order.GetOrderStatusDescription(order.OrderStatus)] }
                };

                return new JsonResult(apiResponse);
            }

            int cartCount = order.Cart?.Count ?? 0;

            decimal? productsPrice;

            if (cartCount < 1)
            {
                productsPrice = decimal.Parse(Model.ProductsPrice, NumberStyles.Float, CultureInfo.InvariantCulture);

                if (productsPrice < 0M)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.IncorrectParameters,
                        Messages = new() { localizer["errorInvalidInput"] }
                    };

                    return new JsonResult(apiResponse);
                }
            }
            else
            {
                productsPrice = null;
            }

            if (cartCount < 1 && Model.Invoice == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new() { localizer["errorInvoicePhoto"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.PaymentMethod != null && order.PaymentMethod != PaymentMethod.Cash && Model.Invoice != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AlreadyPaidForOrder,
                    Messages = new() { localizer["errorUpdateInvoiceClientPaidForOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            Expression<Func<Client, bool>> clientFilter = c => c.Id == order.ClientId;

            ProjectionDefinition<Client, AccountNotificationInfo> clientProjection = Builders<Client>.Projection
                .As<AccountNotificationInfo>();

            AccountNotificationInfo clientInfo = await clientsRepository.GetOneAsAsync(clientFilter, clientProjection);

            if (clientInfo == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (productsPrice != null)
            {
                order.ProductsPrice = productsPrice.Value;
            }

            if (Model.Invoice != null)
            {
                order = fareCalculator.CalculateOrderFees(order);
            }

            string invoiceMessageText = string.Format(CultureInfo.InvariantCulture, localizer["chatInvoiceMessage"],
                order.ProductsPrice, order.SerialNumber);

            OrderChatMessage invoiceMessage = new OrderChatMessage()
            {
                Id = ObjectId.GenerateNewId(),
                UserId = captain.Id,
                OrderId = order.Id,
                AccountType = AccountType.Captain,
                Message = invoiceMessageText,
                MessageType = MessageType.Text,
                SendTime = DateTime.UtcNow,
            };

            List<OrderChatMessage> messages = new List<OrderChatMessage>()
            {
                invoiceMessage
            };

            OrderInvoice orderInvoice;

            if (Model.Invoice != null)
            {
                ObjectId orderInvoiceId = ObjectId.GenerateNewId();

                string fileName = filesService.CreateFileName(orderInvoiceId.ToString(), Model.Invoice);

                (bool result, string url) uploadResult = await storageService.StoreFileAsync(storageService.GetConfiguration().OrdersContainer,
                    fileName, Model.Invoice);

                if (!uploadResult.result)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.UploadError,
                        Messages = new List<string>() { localizer["errorUploadInvoice"] }
                    };

                    return new JsonResult(apiResponse);
                }

                string invoiceUrl = uploadResult.url;

                OrderChatMessage orderInvoiceMessage = new OrderChatMessage()
                {
                    Id = ObjectId.GenerateNewId(),
                    UserId = captain.Id,
                    OrderId = order.Id,
                    AccountType = AccountType.Captain,
                    Message = invoiceUrl,
                    MessageType = MessageType.Image,
                    SendTime = DateTime.UtcNow.AddSeconds(1),
                };

                messages.Add(orderInvoiceMessage);

                orderInvoice = new OrderInvoice()
                {
                    Id = orderInvoiceId,
                    Url = invoiceUrl,
                    Time = DateTime.UtcNow
                };
            }
            else
            {
                orderInvoice = null;
            }

            DatabaseOperationResult operation = await transactionalRepository.CaptainPickedUpOrder(order, orderInvoice, messages);

            bool isSuccess = operation.Result;

            if (!isSuccess)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            if (clientInfo?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.CaptainPickedUpOrderEvent },
                    { Notifications.Data, order.Id.ToString() },
                    { Notifications.Uid, clientInfo.Uid.ToString() }
                };

                string arabicMessage, englishMessage;

                if (Model.Invoice != null)
                {
                    arabicMessage = "issuedInvoiceAr";
                    englishMessage = "issuedInvoiceEn";
                }
                else
                {
                    arabicMessage = "pickedUpOrderAr";
                    englishMessage = "pickedUpOrderEn";
                }

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = localizer["appName"],
                    EnglishTitle = localizer["appName"],
                    ArabicMessage = string.Format(backgroundServicesLocalizer[arabicMessage], captain.Name),
                    EnglishMessage = string.Format(backgroundServicesLocalizer[englishMessage], captain.Name),
                    Link = null,
                    Data = dataPayload,
                    IsRead = false,
                    Time = DateTime.UtcNow
                };

                BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToClient(clientInfo.Id, appNotification));

                if (!string.IsNullOrWhiteSpace(clientInfo?.Token))
                {
                    NotificationPayload notificationPayload;

                    if (clientInfo.Language == Application.EnglishLanguage)
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = appNotification.EnglishTitle,
                            Body = appNotification.EnglishMessage,
                            Sound = Notifications.SoundFileName,
                        };
                    }
                    else
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = appNotification.ArabicTitle,
                            Body = appNotification.ArabicMessage,
                            Sound = Notifications.SoundFileName,
                        };
                    }

                    BackgroundJob.Enqueue(() => notificationService.NotifyClientAsync(notificationPayload, dataPayload, clientInfo.Token, null));
                }
            }

            if (order.OrdersReceivingPlatform == BranchOrdersReceivingPlatform.Grubtech)
            {
                DateTime pickedUpOrderTime = (operation.Data as Order)?.PickUpTime ?? DateTime.UtcNow;

                BackgroundJob.Enqueue(() => grubtechApiService.DeliveryStarted(order.Id, pickedUpOrderTime));
            }

            if (order.EmployeeId != null && order.OrdersReceivingPlatform == BranchOrdersReceivingPlatform.HumHumPartnersApp)
            {
                Expression<Func<Employee, bool>> employeeFilter = e => e.Id == order.EmployeeId;

                ProjectionDefinition<Employee, AccountNotificationInfo> employeeProjection = Builders<Employee>.Projection
                    .As<AccountNotificationInfo>();

                AccountNotificationInfo employeeInfo = await employeesRepository.GetOneAsAsync(employeeFilter, employeeProjection);

                if (!string.IsNullOrWhiteSpace(employeeInfo?.Token))
                {
                    Dictionary<string, string> dataPayload = new Dictionary<string, string>
                    {
                        { Notifications.Event, Notifications.CaptainPickedUpOrderEvent },
                        { Notifications.Data, order.Id.ToString() },
                        { Notifications.Uid, employeeInfo.Uid.ToString() }
                    };

                    BackgroundJob.Enqueue(() => notificationService.NotifyEmployeeAsync(null, dataPayload, employeeInfo.Token, null));
                }
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> FinishOrder([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] CaptainRateModel Model, [FromServices] IDatabaseRepository<Client> clientsRepository,
            [FromServices] IDatabaseRepository<Store> storesRepository,
            [FromServices] IDatabaseRepository<Company> companiesRepository,
            [FromServices] GrubtechApiService grubtechApiService,
            [FromServices] IFeesCalculator feesCalculator,
            [FromServices] ICaptainsFeesCalculator captainsFeesCalculator,
            [FromServices] IOrdersTransactionalRepository transactionalRepository,
            [FromServices] IRedisStorageRepository settingsRepository,
            [FromServices] IPayoutService payoutService,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer,
            [FromServices] IEncryptionService encryptionService,
            [FromServices] INotificationStorageService notificationStorage,
            [FromServices] INotificationService notificationService,
            [FromServices] TransportGeneralAuthorityService tgaService,
            [FromServices] CITCService citcService)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> captainFilter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(captainFilter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId orderObjectId = new ObjectId(Model.OrderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                .Include(o => o.ClientId)
                .Include(o => o.CaptainId)
                .Include(o => o.StoreId)
                .Include(o => o.EmployeeId)
                .Include(o => o.CaptainsCompanyId)
                .Include(o => o.SerialNumber)
                .Include(o => o.ProductsPrice)
                .Include(o => o.DeliveryPrice)
                .Include(o => o.ServiceFees)
                .Include(o => o.CaptainDeliveryPrice)
                .Include(o => o.CaptainFees)
                .Include(o => o.Coupon)
                .Include(o => o.Offer)
                .Include(o => o.Wallet)
                .Include(o => o.NetAmount)
                .Include(o => o.OrderStatus)
                .Include(o => o.PaymentMethod)
                .Include(o => o.IsCashOnlyStore)
                .Include(o => o.OrdersReceivingPlatform);

            Order order = await ordersRepository.GetOneAsync(orderFilter, orderProjection);

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.CaptainId != captain.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherCaptainOrder,
                    Messages = new() { localizer["errorOtherCaptainOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.OrderStatus != OrderStatus.CaptainPickedUp)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[Order.GetOrderStatusDescription(order.OrderStatus)] }
                };

                return new JsonResult(apiResponse);
            }

            Expression<Func<Client, bool>> clientFilter = c => c.Id == order.ClientId;

            ProjectionDefinition<Client, AccountNotificationInfo> clientProjection = Builders<Client>.Projection
                .As<AccountNotificationInfo>();

            AccountNotificationInfo clientInfo = await clientsRepository.GetOneAsAsync(clientFilter, clientProjection);

            if (clientInfo == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            CaptainFeesCalculations captainFeesCalculations;

            if (captain.HasSalary)
            {
                if (order.EmployeeId == null || order.IsCashOnlyStore)
                {
                    captainFeesCalculations = await captainsFeesCalculator.SalaryCaptainNotContractedStore(order);
                }
                else
                {
                    captainFeesCalculations = await captainsFeesCalculator.SalaryCaptainContractedStore(order);
                }
            }
            else
            {
                if (order.EmployeeId == null || order.IsCashOnlyStore)
                {
                    captainFeesCalculations = await captainsFeesCalculator.FreelancerCaptainNotContractedStore(order);
                }
                else
                {
                    captainFeesCalculations = await captainsFeesCalculator.FreelancerCaptainContractedStore(order);
                }
            }

            order = captainFeesCalculations.Order;

            CaptainDue captainDue = captainFeesCalculations.CaptainDue;

            CaptainPayment captainPayment = captainFeesCalculations.CaptainPayment;

            decimal captainDueAmount = captainDue?.Amount ?? 0M;

            decimal captainPaymentAmount = captainPayment?.Amount ?? 0M;

            decimal paymentAmount = Math.Round(captainPaymentAmount - captainDueAmount, 2, MidpointRounding.AwayFromZero);

            if (paymentAmount < 0M)
            {
                captainPayment = null;

                captainDue.Amount = Math.Round(captainDueAmount - captainPaymentAmount, 2, MidpointRounding.AwayFromZero);
            }
            else if (paymentAmount > 0M)
            {
                captainPayment.Amount = paymentAmount;

                captainDue = null;
            }
            else
            {
                captainPayment = null;
                captainDue = null;
            }

            ClientPayment clientPayment;

            if (order.Coupon?.IsCashback == true)
            {
                string serialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant();

                clientPayment = new ClientPayment()
                {
                    ClientId = order.ClientId,
                    OrderId = order.Id,
                    SerialNumber = serialNumber,
                    Amount = order.Coupon.TotalValue,
                    PaymentTime = DateTime.UtcNow,
                    PaymentType = ClientPaymentType.CashbackCoupon,
                };
            }
            else
            {
                clientPayment = null;
            }

            ClientDue clientDue;

            if (order.Wallet != null)
            {
                string serialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant();

                clientDue = new ClientDue()
                {
                    ClientId = order.ClientId,
                    OrderId = order.Id,
                    SerialNumber = serialNumber,
                    Amount = order.Wallet.Value,
                    TimeAdded = DateTime.UtcNow,
                    DueType = ClientDueType.WalletWithdrawal,
                };
            }
            else
            {
                clientDue = null;
            }

            StoreDue storeDue;

            if (order.EmployeeId != null && order.StoreId != null)
            {
                Expression<Func<Store, bool>> storeFilter = s => s.Id == order.StoreId;

                ProjectionDefinition<Store> storeProjection = Builders<Store>.Projection
                    .Include(s => s.CommissionType)
                    .Include(s => s.CommissionAmount);

                Store store = await storesRepository.GetOneAsync(storeFilter, storeProjection);

                (decimal vatValue, StoreDue storeDue) result = await feesCalculator.CalculateStoreCommission(order, store);

                order.VatValue = result.vatValue;
                storeDue = result.storeDue;
            }
            else
            {
                storeDue = null;
            }

            Company company;
            CompanyPayment companyPayment;

            if (order.CaptainsCompanyId != null)
            {
                Expression<Func<Company, bool>> companyFilter = c => c.Id == order.CaptainsCompanyId;

                ProjectionDefinition<Company> companyProjection = Builders<Company>.Projection
                    .Include(c => c.CommissionPerOrderType)
                    .Include(c => c.CommissionPerOrder)
                    .Include(c => c.AutomaticCaptainsPayouts);

                company = await companiesRepository.GetOneAsync(companyFilter, companyProjection);

                companyPayment = feesCalculator.CalculateCaptainsCompanyCommission(order, company);
            }
            else
            {
                company = null;

                companyPayment = null;
            }

            order.CaptainWallet = captain.Wallet;

            DatabaseOperationResult operation = await transactionalRepository.CaptainFinishOrder(order, Model, captainDue,
                captainPayment, clientDue, clientPayment, storeDue, companyPayment);

            if (!operation.Result)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.OrdersReceivingPlatform == BranchOrdersReceivingPlatform.Grubtech)
            {
                DateTime dropOffTime = (operation.Data as Order)?.DropOffTime ?? DateTime.UtcNow;

                BackgroundJob.Enqueue(() => grubtechApiService.DeliveryCompleted(order.Id, dropOffTime));
            }

            if (captainPayment != null)
            {
                bool sendCaptainPayment = company != null ? company.AutomaticCaptainsPayouts : (bool)await settingsRepository
                    .GetRedisValueAsync(nameof(SettingsViewModel.AutomaticCaptainsPayouts), true);

                if (sendCaptainPayment)
                {
                    decimal captainWalletDifference = captainPayment.Amount + captain.Wallet;

                    if (captainWalletDifference > 0)
                    {
                        BackgroundJob.Enqueue(() => payoutService.SendCaptainPaymentAsync(captain, captainPayment, captainWalletDifference));

                        //string jobId = $"payout_{captainPayment.Id}";

                        //RecurringJobUtils.AddOrUpdateThenTrigger(jobId, () => payoutService.SendCaptainPaymentAsync(captain, captainPayment), Cron.MinuteInterval(3), logger, TimeZoneInfo.Local);
                    }
                }

                if (captain.EnableNotifications)
                {
                    Dictionary<string, string> dataPayload = new Dictionary<string, string>
                    {
                        { Notifications.Event, Notifications.AddedBalanceToWallet },
                        { Notifications.Uid, captain.Uid.ToString() }
                    };

                    AppNotification appNotification = new AppNotification()
                    {
                        ArabicTitle = localizer["appName"],
                        EnglishTitle = localizer["appName"],
                        ArabicMessage = string.Format(backgroundServicesLocalizer["addedToWalletMessageAr"], captainPayment.Amount, backgroundServicesLocalizer["currencySymbolAr"]),
                        EnglishMessage = string.Format(backgroundServicesLocalizer["addedToWalletMessageEn"], captainPayment.Amount, backgroundServicesLocalizer["currencySymbolEn"]),
                        Link = null,
                        Data = dataPayload,
                        IsRead = false,
                        Time = DateTime.UtcNow
                    };

                    BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(captain.Id, appNotification));

                    if (!string.IsNullOrWhiteSpace(captain.Token))
                    {
                        NotificationPayload notificationPayload;

                        if (captain.Language == Application.EnglishLanguage)
                        {
                            notificationPayload = new NotificationPayload()
                            {
                                Title = appNotification.EnglishTitle,
                                Body = appNotification.EnglishMessage,
                                Sound = Notifications.SoundFileName,
                            };
                        }
                        else
                        {
                            notificationPayload = new NotificationPayload()
                            {
                                Title = appNotification.ArabicTitle,
                                Body = appNotification.ArabicMessage,
                                Sound = Notifications.SoundFileName,
                            };
                        }

                        BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(notificationPayload, dataPayload, captain.Token, null, null));
                    }
                }
            }

            if (captainDue != null && captain.EnableNotifications)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.DeductedBalanceFromWallet },
                    { Notifications.Uid, captain.Uid.ToString() }
                };

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = localizer["appName"],
                    EnglishTitle = localizer["appName"],
                    ArabicMessage = string.Format(backgroundServicesLocalizer["deductedFromWalletMessageAr"], captainDue.Amount, backgroundServicesLocalizer["currencySymbolAr"]),
                    EnglishMessage = string.Format(backgroundServicesLocalizer["deductedFromWalletMessageEn"], captainDue.Amount, backgroundServicesLocalizer["currencySymbolEn"]),
                    Link = null,
                    Data = dataPayload,
                    IsRead = false,
                    Time = DateTime.UtcNow
                };

                BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(captain.Id, appNotification));

                if (!string.IsNullOrWhiteSpace(captain.Token))
                {
                    NotificationPayload notificationPayload;

                    if (captain.Language == Application.EnglishLanguage)
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = appNotification.EnglishTitle,
                            Body = appNotification.EnglishMessage,
                            Sound = Notifications.SoundFileName,
                        };
                    }
                    else
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = appNotification.ArabicTitle,
                            Body = appNotification.ArabicMessage,
                            Sound = Notifications.SoundFileName,
                        };
                    }

                    BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(notificationPayload, dataPayload, captain.Token, null, null));
                }
            }

            if (clientInfo?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.CaptainFinishedOrderEvent },
                    { Notifications.Data, order.Id.ToString() },
                    { Notifications.Uid, clientInfo.Uid.ToString() }
                };

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = backgroundServicesLocalizer["appName"],
                    EnglishTitle = backgroundServicesLocalizer["appName"],
                    ArabicMessage = backgroundServicesLocalizer["finishedOrderAr"],
                    EnglishMessage = backgroundServicesLocalizer["finishedOrderEn"],
                    Link = null,
                    Data = dataPayload,
                    IsRead = false,
                    Time = DateTime.UtcNow
                };

                BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToClient(clientInfo.Id, appNotification));

                if (!string.IsNullOrWhiteSpace(clientInfo?.Token))
                {
                    NotificationPayload notificationPayload;

                    if (clientInfo.Language == Application.EnglishLanguage)
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = appNotification.EnglishTitle,
                            Body = appNotification.EnglishMessage,
                            Sound = Notifications.SoundFileName,
                        };
                    }
                    else
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = appNotification.ArabicTitle,
                            Body = appNotification.ArabicMessage,
                            Sound = Notifications.SoundFileName,
                        };
                    }

                    BackgroundJob.Enqueue(() => notificationService.NotifyClientAsync(notificationPayload, dataPayload, clientInfo.Token, null));
                }

                if (clientPayment != null)
                {
                    dataPayload = new Dictionary<string, string>
                    {
                        { Notifications.Event, Notifications.AddedBalanceToWallet },
                        { Notifications.Uid, clientInfo.Uid.ToString() }
                    };

                    appNotification = new AppNotification()
                    {
                        ArabicTitle = localizer["appName"],
                        EnglishTitle = localizer["appName"],
                        ArabicMessage = string.Format(backgroundServicesLocalizer["addedToWalletMessageAr"], clientPayment.Amount, backgroundServicesLocalizer["currencySymbolAr"]),
                        EnglishMessage = string.Format(backgroundServicesLocalizer["addedToWalletMessageEn"], clientPayment.Amount, backgroundServicesLocalizer["currencySymbolEn"]),
                        Link = null,
                        Data = dataPayload,
                        IsRead = false,
                        Time = DateTime.UtcNow
                    };

                    BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToClient(clientInfo.Id, appNotification));

                    if (!string.IsNullOrWhiteSpace(clientInfo?.Token))
                    {
                        NotificationPayload notificationPayload;

                        if (clientInfo.Language == Application.EnglishLanguage)
                        {
                            notificationPayload = new NotificationPayload()
                            {
                                Title = appNotification.EnglishTitle,
                                Body = appNotification.EnglishMessage,
                                Sound = Notifications.SoundFileName,
                            };
                        }
                        else
                        {
                            notificationPayload = new NotificationPayload()
                            {
                                Title = appNotification.ArabicTitle,
                                Body = appNotification.ArabicMessage,
                                Sound = Notifications.SoundFileName,
                            };
                        }

                        BackgroundJob.Enqueue(() => notificationService.NotifyClientAsync(notificationPayload, dataPayload, clientInfo.Token, null));
                    }
                }

                if (clientDue != null)
                {
                    dataPayload = new Dictionary<string, string>
                    {
                        { Notifications.Event, Notifications.DeductedBalanceFromWallet },
                        { Notifications.Uid, clientInfo.Uid.ToString() }
                    };

                    appNotification = new AppNotification()
                    {
                        ArabicTitle = localizer["appName"],
                        EnglishTitle = localizer["appName"],
                        ArabicMessage = string.Format(backgroundServicesLocalizer["deductedFromWalletMessageAr"], clientDue.Amount, backgroundServicesLocalizer["currencySymbolAr"]),
                        EnglishMessage = string.Format(backgroundServicesLocalizer["deductedFromWalletMessageEn"], clientDue.Amount, backgroundServicesLocalizer["currencySymbolEn"]),
                        Link = null,
                        Data = dataPayload,
                        IsRead = false,
                        Time = DateTime.UtcNow
                    };

                    BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToClient(clientInfo.Id, appNotification));

                    if (!string.IsNullOrWhiteSpace(clientInfo?.Token))
                    {
                        NotificationPayload notificationPayload;

                        if (clientInfo.Language == Application.EnglishLanguage)
                        {
                            notificationPayload = new NotificationPayload()
                            {
                                Title = appNotification.EnglishTitle,
                                Body = appNotification.EnglishMessage,
                                Sound = Notifications.SoundFileName,
                            };
                        }
                        else
                        {
                            notificationPayload = new NotificationPayload()
                            {
                                Title = appNotification.ArabicTitle,
                                Body = appNotification.ArabicMessage,
                                Sound = Notifications.SoundFileName,
                            };
                        }

                        BackgroundJob.Enqueue(() => notificationService.NotifyClientAsync(notificationPayload, dataPayload, clientInfo.Token, null));
                    }
                }
            }

            StackExchange.Redis.RedisKey[] settingsKeys = new StackExchange.Redis.RedisKey[]
            {
                nameof(SettingsViewModel.AllowSendingOrdersDataToTGA),
                nameof(SettingsViewModel.AllowSendingOrdersToCITC)
            };

            IDictionary<StackExchange.Redis.RedisKey, StackExchange.Redis.RedisValue> settingsValue = await settingsRepository.GetRedisValuesAsync(settingsKeys);

            bool sendToTga = captain.SentDataToTGA && (bool)settingsValue[nameof(SettingsViewModel.AllowSendingOrdersDataToTGA)].GetValueOrDefault(false);

            if (sendToTga)
            {
                Order updatedOrder = operation.Data as Order;

                BackgroundJob.Enqueue(() => tgaService.UpdateOrder(order));
            }

            bool sendToCITC = !string.IsNullOrWhiteSpace(captain.CITCReferenceCode) && (bool)settingsValue[nameof(SettingsViewModel.AllowSendingOrdersToCITC)].GetValueOrDefault(false);

            if (sendToCITC)
            {
                BackgroundJob.Enqueue(() => citcService.ExecuteOrder(order.Id));
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success
            };

            return new JsonResult(apiResponse);
        }
    }
}
