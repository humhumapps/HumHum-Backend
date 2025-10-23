using Hangfire;
using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Captains;
using HumHum.Backend.ApiModels.Clients;
using HumHum.Backend.ApiModels.Clients.Orders;
using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.Areas.Captains;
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
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Clients.Controllers
{
    [Area("Clients")]
    [Authorize(AuthenticationSchemes = Global.ClientsScheme, Policy = Global.ClientPolicy, Roles = Global.ClientRole)]
    public class OrdersController : Controller
    {
        private readonly IDatabaseRepository<Client> clientsRepository;
        private readonly IDatabaseRepository<Order> ordersRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public OrdersController(IDatabaseRepository<Client> clientsRepository, IDatabaseRepository<Order> ordersRepository,
            IAccountService accountService, IStringLocalizer<SharedResource> localizer)
        {
            this.clientsRepository = clientsRepository;
            this.ordersRepository = ordersRepository;
            this.accountService = accountService;
            this.localizer = localizer;
        }

        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetOngoingOrders([FromHeader(Name = Application.UidHeader)] string Uid, int page = 1)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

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

            Expression<Func<Order, bool>> orderFilter = o => o.ClientId == client.Id
                && (o.OrderStatus == OrderStatus.Confirmed || o.OrderStatus == OrderStatus.AcceptedByCaptain
                || o.OrderStatus == OrderStatus.CaptainPickedUp);

            ProjectionDefinition<Order, ClientOrderSummary> projection = Builders<Order>.Projection.As<ClientOrderSummary>();

            (long count, IReadOnlyList<ClientOrderSummary> documents) orders = await ordersRepository
                .GetManyAsync(page, Application.DefaultApiPageSize, orderFilter, projection);

            int pages = (int)(((orders.count - 1) / Application.DefaultApiPageSize) + 1);

            int currentPage = page > pages ? pages : page;

            PaginationModel<ClientOrderSummary> model = new PaginationModel<ClientOrderSummary>(currentPage,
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
        public async Task<JsonResult> GetPreviousOrder([FromHeader(Name = Application.UidHeader)] string Uid, int page = 1)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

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

            Expression<Func<Order, bool>> orderFilter = o => o.ClientId == client.Id && (o.OrderStatus == OrderStatus.CaptainDroppedOff
            || o.OrderStatus == OrderStatus.CanceledByClient || o.OrderStatus == OrderStatus.CanceledByCaptain
            || o.OrderStatus == OrderStatus.NoCaptainsFound);

            ProjectionDefinition<Order, ClientOrderSummary> projection = Builders<Order>.Projection.As<ClientOrderSummary>();

            (long count, IReadOnlyList<ClientOrderSummary> documents) orders = await ordersRepository
                .GetManyAsync(page, Application.DefaultApiPageSize, orderFilter, projection);

            int pages = (int)(((orders.count - 1) / Application.DefaultApiPageSize) + 1);

            int currentPage = page > pages ? pages : page;

            PaginationModel<ClientOrderSummary> model = new PaginationModel<ClientOrderSummary>(currentPage,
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
            [DatabaseObjectId(true)] string orderId, [FromServices] IDatabaseRepository<Store> storesRepository)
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

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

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

            ObjectId orderObjectId = new ObjectId(orderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            var captainLookupStage = new LookupStageDefinition<Order>()
            {
                InnerCollectionName = DatabaseDocumentUtils.GetCollectionName<Captain>(),
                OuterKey = new ExpressionFieldDefinition<Order, ObjectId?>(o => o.CaptainId).RenderField(),
                InnerKey = new ExpressionFieldDefinition<Captain, ObjectId>(c => c.Id).RenderField(),
                ResultField = new ExpressionFieldDefinition<ClientOrderDetails, CaptainsDetails>(c => c.Captain).RenderField(),
            };

            ClientOrderDetails orderDetails = await ordersRepository
                .GetOneJoinedAsync<ClientOrderDetails>(captainLookupStage, null, orderFilter, null);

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

            if (orderDetails.ClientId != client.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherClientOrder,
                    Messages = new List<string>() { localizer["errorOtherClientOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (orderDetails.StoreId != null)
            {
                Expression<Func<Store, bool>> storeFilter = s => s.Id == orderDetails.StoreId.Value;

                ProjectionDefinition<Store, StoreModel> storeProjection = Builders<Store>.Projection.As<StoreModel>();

                orderDetails.Store = await storesRepository.GetOneAsAsync(storeFilter, storeProjection);
            }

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
        [ModelFilter]
        public async Task<JsonResult> CreateOrder([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] CreateOrderModel Model, [FromServices] IDatabaseRepository<Branch> branchesRepository,
            [FromServices] IEncryptionService encryptionService,
            [FromServices] IDatabaseRepository<StoreProducts> storeProductsRepository,
            [FromServices] IDatabaseRepository<City> citiesRepository,
            [FromServices] IDatabaseRepository<GrubtechBranchProducts> grubtechBranchProductsRepository,
            [FromServices] IDatabaseRepository<Offer> offersRepository,
            [FromServices] IGeoService geoService,
            [FromServices] IFeesCalculator feesCalculator)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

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

            string serialNumber = (await encryptionService.GenerateRandomSerialAsync(true, 8)).ToUpperInvariant();

            string prefixedSerialNumber = string.Format(CultureInfo.InvariantCulture, "Hum-{0}", serialNumber);

            Order order = new Order()
            {
                ClientId = client.Id,
                SerialNumber = prefixedSerialNumber,
                Cart = new List<CartProduct>(),
                Note = Model.Note,
                StartTime = DateTime.UtcNow,
                OrderStatus = OrderStatus.UnConfirmed,
                OrderDispatch = new OrderDispatch(),
                PaymentMethod = null,
                Invoices = new List<OrderInvoice>(),
                ClientOrderPaymentStatus = ClientOrderPaymentStatus.DidNotPay
            };

            List<Offer> offers;

            DateTime nowLocal = DateTime.UtcNow.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier);
            nowLocal = DateTime.SpecifyKind(nowLocal, DateTimeKind.Utc);

            List<BranchProducts> branchProducts;

            if (Model.IsRegisteredStore)
            {
                BranchModel branch = await branchesRepository.GetOneJoinedAsync<Store, ObjectId, BranchModel>(b => b.Id == Model.BranchId,
                    b => b.StoreId, s => s.Id, (b, s) => new BranchModel()
                    {
                        Id = b.Id,
                        StoreId = s.Id,
                        Store = new StoreModel()
                        {
                            Id = s.Id,
                            Categories = s.Categories,
                            ArabicName = s.ArabicName,
                            EnglishName = s.EnglishName,
                            MinimumOrderAmount = s.MinimumOrderAmount,
                            Rating = s.Rating,
                            Image = s.Image,
                            IsActive = s.IsActive,
                            IsCashOnly = s.IsCashOnly,
                        },
                        EmployeeId = b.EmployeeId,
                        Address = b.Address,
                        Location = b.Location,
                        WeekWorkSchedule = b.WorkSchedule,
                        MenusImages = s.MenuImages,
                        BranchProducts = b.BranchProducts,
                        OrdersReceivingPlatform = b.OrdersReceivingPlatform,
                        ExternalBranchId = b.ExternalBranchId
                    });

                if (branch == null || branch.Store == null)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.StoreNotFound,
                        Messages = new List<string>() { localizer["errorStoreNotFound"].Value }
                    };

                    return new JsonResult(apiResponse);
                }

                if (branch.WeekWorkSchedule != null)
                {
                    DayOfWeek dayOfWeek = DateTime.UtcNow.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier).DayOfWeek;

                    switch (dayOfWeek)
                    {
                        case DayOfWeek.Saturday:
                            branch.WorkSchedule = branch.WeekWorkSchedule.Saturday;
                            break;
                        case DayOfWeek.Sunday:
                            branch.WorkSchedule = branch.WeekWorkSchedule.Sunday;
                            break;
                        case DayOfWeek.Monday:
                            branch.WorkSchedule = branch.WeekWorkSchedule.Monday;
                            break;
                        case DayOfWeek.Tuesday:
                            branch.WorkSchedule = branch.WeekWorkSchedule.Tuesday;
                            break;
                        case DayOfWeek.Wednesday:
                            branch.WorkSchedule = branch.WeekWorkSchedule.Wednesday;
                            break;
                        case DayOfWeek.Thursday:
                            branch.WorkSchedule = branch.WeekWorkSchedule.Thursday;
                            break;
                        case DayOfWeek.Friday:
                            branch.WorkSchedule = branch.WeekWorkSchedule.Friday;
                            break;
                    }
                }

                order.StoreId = branch.Store.Id;
                order.IsCashOnlyStore = branch.Store.IsCashOnly;
                order.BranchId = branch.Id;
                order.EmployeeId = branch.EmployeeId;
                order.OrderType = OrderType.Normal;
                order.PickUpLocation = new DefinedLocation()
                {
                    Name = this.IsCurrentLanguage(Application.ArabicLanguage) ? branch.Store.ArabicName : branch.Store.EnglishName,
                    Address = branch.Address,
                    Image = branch.Store.Image,
                    Location = branch.Location
                };
                order.OrdersReceivingPlatform = branch.OrdersReceivingPlatform;
                order.ExternalBranchId = branch.ExternalBranchId;

                order.Store = new StoreMenu()
                {
                    Id = branch.StoreId,
                    MinimumOrderAmount = branch.Store.MinimumOrderAmount,
                    MenuImages = branch.MenusImages,
                    Rating = branch.Store.Rating
                };

                branchProducts = branch.BranchProducts;

                /*                FilterDefinition<Offer> offersFilter = Builders<Offer>.Filter
                                                .Where(o => (o.BeginningDate == null || o.BeginningDate <= nowLocal)
                                                    && (o.ExpirationDate == null || o.ExpirationDate >= nowLocal)
                                                    && (o.RemainingUsage == null || o.RemainingUsage > 0)
                                                    && (o.TargetStores == null || o.TargetStores.Any(s => s == order.StoreId))
                                                    && (o.TargetClients == null || o.TargetClients.Any(c => c == order.ClientId)));*/

                FieldDefinition<Offer> storeIdsField = new ExpressionFieldDefinition<Offer, List<ObjectId>>(o => o.TargetStores);

                FilterDefinition<Offer> storesIdFilter = Builders<Offer>.Filter.Eq(o => o.TargetStores, null) | Builders<Offer>.Filter.AnyEq(storeIdsField, order.StoreId);

                SortDefinition<Offer> offersSort = Builders<Offer>.Sort.Ascending(o => o.Position);

                offers = await offersRepository.GetManyAsync(storesIdFilter, sort: offersSort);
            }
            else
            {
                order.OrderType = OrderType.FastShipping;
                order.PickUpLocation = Model.CustomStore;

                FilterDefinition<City> cityFilter = Builders<City>.Filter.Ne(c => c.ServiceZone, null) & Builders<City>.Filter.GeoIntersects(c => c.ServiceZone, order.PickUpLocation.Location);

                City city = await citiesRepository.GetOneAsync(cityFilter);

                if (city == null || city.ServiceStatus == ServiceStatus.NotAvailable)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.LocationOutsideServiceZone,
                        Messages = new List<string>() { localizer["errorOutsideServiceZone"] }
                    };

                    return new JsonResult(apiResponse);
                }

                offers = null;
                branchProducts = null;
            }

            order.DropOffLocation = Model.DropOffLocation;

            int? distance = await geoService.GetDistanceAsync(order.PickUpLocation.Location, order.DropOffLocation.Location);

            if (distance == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new List<string>() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            order.Distance = distance.Value;
            order.Route = await geoService.GetRouteAsync(order.PickUpLocation.Location, order.DropOffLocation.Location);

            order = await feesCalculator.GetOrderDeliveryPrice(order);

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new List<string>() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            if (offers?.Count > 0)
            {
                List<OrderWithOffer> todayOrders;

                //Check if any offer requires checking today orders for the client
                bool offerWithClientOrdersCheck = offers.Any(o => o.ClientDailyLimit != null);

                if (offerWithClientOrdersCheck)
                {
                    DateTime utcNow = DateTime.UtcNow;

                    DateTime beforeTwentyFourHours = utcNow - TimeSpan.FromHours(24);
                    DateTime.SpecifyKind(beforeTwentyFourHours, DateTimeKind.Utc);

                    FilterDefinition<Order> todayOrdersFilter = Builders<Order>.Filter
                        .Where(o => o.ClientId == client.Id && o.Offer != null && o.ConfirmationTime >= beforeTwentyFourHours && o.ConfirmationTime <= utcNow
                            && o.OrderStatus != OrderStatus.UnConfirmed && o.OrderStatus != OrderStatus.CanceledByCaptain && o.OrderStatus != OrderStatus.NoCaptainsFound
                            && !(o.OrderStatus == OrderStatus.CanceledByClient && o.CaptainId == null));

                    ProjectionDefinition<Order, OrderWithOffer> projection = Builders<Order>.Projection.As<OrderWithOffer>();

                    todayOrders = await ordersRepository.GetManyAsAsync(todayOrdersFilter, projection);
                }
                else
                {
                    todayOrders = new List<OrderWithOffer>();
                }

                Offer selectedOffer = offers.FirstOrDefault(o =>
                {
                    if (!o.IsActive)
                    {
                        return false;
                    }

                    if (o.PurchaseAmount != null)
                    {
                        if (order.OrderType != OrderType.HasCart)
                        {
                            return false;
                        }

                        if (order.ProductsPrice < o.PurchaseAmount.Value)
                        {
                            return false;
                        }
                    }

                    if (o.RemainingUsage != null && o.RemainingUsage < 1)
                    {
                        return false;
                    }

                    if (o.TargetClients != null && o.TargetClients.All(c => c != client.Id))
                    {
                        return false;
                    }

                    if (o.BeginningDate != null && o.BeginningDate > nowLocal)
                    {
                        return false;
                    }

                    if (o.ExpirationDate != null && o.ExpirationDate < nowLocal)
                    {
                        return false;
                    }

                    if (o.OfferStartTime != null && o.OfferEndTime != null
                        && !DateTimeUtils.IsInTimeOfDayRange(nowLocal, o.OfferStartTime.Value, o.OfferEndTime.Value))
                    {
                        return false;
                    }

                    if (o.ClientDailyLimit == null)
                    {
                        return true;
                    }

                    int usageCount = todayOrders.Count(order => order.Offer.OfferId == o.Id);

                    return usageCount < o.ClientDailyLimit.Value;
                });

                if (selectedOffer != null)
                {
                    order = feesCalculator.UseOffer(order, selectedOffer);
                }
            }

            DatabaseOperationResult operationResult = await ordersRepository.InsertOneAsync(order);

            if (!operationResult.Result)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.StoreNotFound,
                    Messages = new List<string>() { localizer["errorGeneral"].Value }
                };

                return new JsonResult(apiResponse);
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = order
            };

            if (!Model.IsRegisteredStore)
            {
                return new JsonResult(apiResponse);
            }

            List<StoreProducts> storeProducts;

            if (order.OrdersReceivingPlatform == BranchOrdersReceivingPlatform.HumHumPartnersApp)
            {
                FilterDefinition<StoreProducts> storeProductsFilter = Builders<StoreProducts>.Filter.Where(s => s.StoreId == order.StoreId && s.IsAvailable);

                SortDefinition<StoreProducts> storeProductsSort = Builders<StoreProducts>.Sort.Ascending(sp => sp.Position);

                storeProducts = await storeProductsRepository.GetManyAsync(storeProductsFilter, sort: storeProductsSort);
            }
            else
            {
                FilterDefinition<GrubtechBranchProducts> grubtechBranchProductsFilter = Builders<GrubtechBranchProducts>.Filter.Eq(gb => gb.BranchId, order.BranchId);

                GrubtechBranchProducts grubtechBranchProducts = await grubtechBranchProductsRepository.GetOneAsync(grubtechBranchProductsFilter);

                storeProducts = GrubtechUtilities.GetStoreProducts(grubtechBranchProducts, nowLocal.DayOfWeek);
            }

            storeProducts.RemoveAll(sp => !sp.IsAvailable || !(branchProducts.FirstOrDefault(bp => bp.Id == sp.Id)?.IsAvailable ?? true));

            if (storeProducts.Count > 0)
            {
                storeProducts.ForEach(sp => sp.Products.RemoveAll(product =>
                {
                    if (!product.IsAvailable)
                    {
                        return true;
                    }

                    bool isAvailableAtBranch = branchProducts.FirstOrDefault(bp => bp.Id == sp.Id)?.Products.FirstOrDefault(branchProduct => branchProduct.Id == product.Id)?.IsAvailable ?? true;

                    if (!isAvailableAtBranch)
                    {
                        return true;
                    }

                    bool isAvailable;

                    switch (product.WorkSchedule?.ScheduleType)
                    {
                        case ScheduleType.OneShift:
                            isAvailable = DateTimeUtils
                                .IsInTimeOfDayRange(nowLocal, product.WorkSchedule.FirstShiftStart.Value, product.WorkSchedule.FirstShiftEnd.Value);
                            break;
                        case ScheduleType.TwoShifts:
                            isAvailable = DateTimeUtils
                                .IsInTimeOfDayRange(nowLocal, product.WorkSchedule.FirstShiftStart.Value, product.WorkSchedule.FirstShiftEnd.Value)
                                || DateTimeUtils
                                .IsInTimeOfDayRange(nowLocal, product.WorkSchedule.SecondShiftStart.Value, product.WorkSchedule.SecondShiftEnd.Value);
                            break;
                        default:
                            isAvailable = true;
                            break;
                    }

                    return !isAvailable;
                }));

                storeProducts.RemoveAll(sp => sp.Products?.Any() != true);

                if (storeProducts.Count > 0)
                {
                    apiResponse.Values = new Dictionary<string, object>
                    {
                        { Parameters.StoreProducts , storeProducts }
                    };
                }
            }

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> ConfirmOrder([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] ConfirmOrderModel Model,
            [FromServices] IRedisStorageRepository redis,
            [FromServices] IOrdersTransactionalRepository transactionalRepository,
            [FromServices] CITCService citcService,
            [FromServices] IOrdersGateaway ordersGateway)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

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

            ObjectId orderId = new ObjectId(Model.OrderId);

            FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Where(o => o.ClientId == client.Id && (o.OrderStatus == OrderStatus.Confirmed
                || o.OrderStatus == OrderStatus.AcceptedByCaptain || o.OrderStatus == OrderStatus.CaptainPickedUp));

            long ongoingOrdersCount = await ordersRepository.CountAsync(orderFilter);

            StackExchange.Redis.RedisKey[] settingsKeys = new StackExchange.Redis.RedisKey[]
            {
                nameof(SettingsViewModel.ClientOngoingOrdersLimit),
                nameof(SettingsViewModel.AllowSendingOrdersToCITC)
            };

            IDictionary<StackExchange.Redis.RedisKey, StackExchange.Redis.RedisValue> settingsValues = await redis.GetRedisValuesAsync(settingsKeys);

            int clientOngoingOrdersLimit = (int)settingsValues[nameof(SettingsViewModel.ClientOngoingOrdersLimit)].GetValueOrDefault(2);

            if (ongoingOrdersCount >= clientOngoingOrdersLimit)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.ExceededClientOrderLimit,
                    Messages = new List<string>() { localizer["errorExceededClientOrderLimit"] }
                };

                return new JsonResult(apiResponse);
            }

            orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

            ProjectionDefinition<Order> projection = Builders<Order>.Projection
                .Include(o => o.ClientId)
                .Include(o => o.OrderStatus)
                .Include(o => o.Coupon)
                .Include(o => o.Offer);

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

            if (order.ClientId != client.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherClientOrder,
                    Messages = new() { localizer["errorOtherClientOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.OrderStatus != OrderStatus.UnConfirmed)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[Order.GetOrderStatusDescription(order.OrderStatus)] }
                };

                return new JsonResult(apiResponse);
            }

            DatabaseOperationResult operation = await transactionalRepository.ConfirmOrder(order, Model);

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

            bool allowSendingOrderToCITC = (bool)settingsValues[nameof(SettingsViewModel.AllowSendingOrdersToCITC)].GetValueOrDefault(false);

            if (allowSendingOrderToCITC)
            {
                BackgroundJob.Enqueue(() => citcService.CreateOrder(order.Id));
            }

            await ordersGateway.DispatchOrderAsync(order.Id);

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
        public async Task<JsonResult> ConfirmCartOrder([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] ConfirmCartOrderModel Model,
            [FromServices] IRedisStorageRepository redis,
            [FromServices] IDatabaseRepository<Store> storesRepository,
            [FromServices] IOrdersTransactionalRepository transactionalRepository,
            [FromServices] CITCService citcService,
            [FromServices] IOrdersGateaway ordersGateaway)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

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

            ObjectId orderId = new ObjectId(Model.OrderId);

            FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Where(o => o.ClientId == client.Id && (o.OrderStatus == OrderStatus.Confirmed
                || o.OrderStatus == OrderStatus.AcceptedByCaptain || o.OrderStatus == OrderStatus.CaptainPickedUp));

            long ongoingOrdersCount = await ordersRepository.CountAsync(orderFilter);

            StackExchange.Redis.RedisKey[] settingsKeys = new StackExchange.Redis.RedisKey[]
            {
                nameof(SettingsViewModel.ClientOngoingOrdersLimit),
                nameof(SettingsViewModel.AllowSendingOrdersToCITC)
            };

            IDictionary<StackExchange.Redis.RedisKey, StackExchange.Redis.RedisValue> settingsValues = await redis.GetRedisValuesAsync(settingsKeys);

            int clientOngoingOrdersLimit = (int)settingsValues[nameof(SettingsViewModel.ClientOngoingOrdersLimit)].GetValueOrDefault(2);

            if (ongoingOrdersCount >= clientOngoingOrdersLimit)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.ExceededClientOrderLimit,
                    Messages = new List<string>() { localizer["errorExceededClientOrderLimit"] }
                };

                return new JsonResult(apiResponse);
            }

            orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

            ProjectionDefinition<Order> projection = Builders<Order>.Projection
                .Include(o => o.ClientId)
                .Include(o => o.StoreId)
                .Include(o => o.ExternalBranchId)
                .Include(o => o.EmployeeId)
                .Include(o => o.Cart)
                .Include(o => o.ProductsPrice)
                .Include(o => o.OrderStatus)
                .Include(o => o.Coupon)
                .Include(o => o.Offer)
                .Include(o => o.NetAmount)
                .Include(o => o.OrdersReceivingPlatform);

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

            if (order.ClientId != client.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherClientOrder,
                    Messages = new() { localizer["errorOtherClientOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.OrderStatus != OrderStatus.UnConfirmed)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[Order.GetOrderStatusDescription(order.OrderStatus)] }
                };

                return new JsonResult(apiResponse);
            }

            if (!order.Cart.Any())
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.CartIsEmpty,
                    Messages = new() { localizer["errorCartIsEmpty"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.EmployeeId != null && order.PaymentMethod == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.DidNotPayOrder,
                    Messages = new() { localizer["errorDidNotPayOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            DateTime nowLocal = DateTime.UtcNow.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier);

            CartProduct unavailableProduct = order.Cart.FirstOrDefault(product =>
            {
                bool isAvailable;

                switch (product.WorkSchedule?.ScheduleType)
                {
                    case ScheduleType.OneShift:
                        isAvailable = DateTimeUtils
                            .IsInTimeOfDayRange(nowLocal, product.WorkSchedule.FirstShiftStart.Value, product.WorkSchedule.FirstShiftEnd.Value);
                        break;
                    case ScheduleType.TwoShifts:
                        isAvailable = DateTimeUtils
                            .IsInTimeOfDayRange(nowLocal, product.WorkSchedule.FirstShiftStart.Value, product.WorkSchedule.FirstShiftEnd.Value)
                            || DateTimeUtils
                            .IsInTimeOfDayRange(nowLocal, product.WorkSchedule.SecondShiftStart.Value, product.WorkSchedule.SecondShiftEnd.Value);
                        break;
                    default:
                        isAvailable = true;
                        break;
                }

                return !isAvailable;
            });

            if (unavailableProduct != null)
            {
                string productName = this.IsCurrentLanguage(Application.ArabicLanguage) ? unavailableProduct.ArabicName : unavailableProduct.EnglishName;

                string workingShiftsText, firstShiftStart, firstShiftEnd;

                switch (unavailableProduct.WorkSchedule.ScheduleType)
                {
                    case ScheduleType.OneShift:
                        firstShiftStart = unavailableProduct.WorkSchedule.FirstShiftStart.Value.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier).ToString(Formats.Time);
                        firstShiftEnd = unavailableProduct.WorkSchedule.FirstShiftEnd.Value.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier).ToString(Formats.Time);

                        workingShiftsText = $"{localizer["from"]} {firstShiftStart} {localizer["to"]} {firstShiftEnd}";
                        break;
                    case ScheduleType.TwoShifts:
                        firstShiftStart = unavailableProduct.WorkSchedule.FirstShiftStart.Value.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier).ToString(Formats.Time);
                        firstShiftEnd = unavailableProduct.WorkSchedule.FirstShiftEnd.Value.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier).ToString(Formats.Time);

                        string secondShiftStart = unavailableProduct.WorkSchedule.SecondShiftStart.Value.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier).ToString(Formats.Time);
                        string secondShiftEnd = unavailableProduct.WorkSchedule.SecondShiftEnd.Value.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier).ToString(Formats.Time);

                        workingShiftsText = $"{localizer["from"]} {firstShiftStart} {localizer["to"]} {firstShiftEnd} {localizer["and"]} {localizer["from"]} {secondShiftStart} {localizer["to"]} {secondShiftEnd}";
                        break;
                    default:
                        workingShiftsText = "";
                        break;
                }

                string errorMessage = string.Format(localizer["errorUnavailableCartProduct"], productName, workingShiftsText);

                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnavailableCartProduct,
                    Messages = new() { errorMessage }
                };

                return new JsonResult(apiResponse);
            }

            FilterDefinition<Store> storeFilter = Builders<Store>.Filter.Eq(s => s.Id, order.StoreId);

            ProjectionDefinition<Store, decimal?> storeProjection = Builders<Store>.Projection
                .Expression(s => s.MinimumOrderAmount);

            decimal? minimumOrderAmount = await storesRepository.GetOneAsAsync(storeFilter, storeProjection);

            if (minimumOrderAmount != null && order.ProductsPrice < minimumOrderAmount)
            {
                string errorMessage = string.Format(localizer["errorMinimumOrderAmount"], minimumOrderAmount.Value, localizer["currencySymbol"]);

                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.MinimumOrderAmount,
                    Messages = new() { errorMessage }
                };

                return new JsonResult(apiResponse);
            }

            /*            if (order.EmployeeId != null && order.NetAmount > 100M)
                        {
                            apiResponse = new ApiResponse()
                            {
                                Error = true,
                                Code = ApiCodes.CashIsNotAvailable,
                                Messages = new List<string>() { localizer["errorCashIsNotAvailable"].Value }
                            };

                            return new JsonResult(apiResponse);
                        }*/

            DatabaseOperationResult operation = await transactionalRepository.ConfirmCartOrder(order, null, Model.Note);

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

            bool allowSendingOrderToCITC = (bool)settingsValues[nameof(SettingsViewModel.AllowSendingOrdersToCITC)].GetValueOrDefault(false);

            if (allowSendingOrderToCITC)
            {
                BackgroundJob.Enqueue(() => citcService.CreateOrder(order.Id));
            }

            if (order.OrdersReceivingPlatform == BranchOrdersReceivingPlatform.HumHumPartnersApp)
            {
                await ordersGateaway.DispatchOrderAsync(order.Id);
            }
            else
            {
                ordersGateaway.SendOrderToGrubtech(order.Id, order.ExternalBranchId);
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
        public async Task<JsonResult> SendChatImageMessage([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromForm][DatabaseObjectId(true)] string orderId,
            [FromForm][Required(ErrorMessage = "errorImageRequired")] IFormFile image,
            [FromServices] IDatabaseRepository<Client> clientsRepository,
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
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new List<string>() { localizer["errorImageRequired"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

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

            ObjectId orderObjectId = new ObjectId(orderId);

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

            if (order.ClientId != client.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherClientOrder,
                    Messages = new() { localizer["errorOtherClientOrder"] }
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
                .StoreFileAsync(storageService.GetConfiguration().SupportChatContainer, fileName, image);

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
                UserId = client.Id,
                OrderId = order.Id,
                AccountType = AccountType.Client,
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
                var captainsHub = serviceProvider.GetService<IHubContext<CaptainsChatHub>>();

                await captainsHub.Clients.User(order.CaptainId.Value.ToString()).SendAsync("NewMessage", chatMessage);
            }
            catch
            {

            }

            Expression<Func<Captain, bool>> captainFilter = c => c.Id == order.CaptainId && c.Token != null;

            ProjectionDefinition<Captain> captainProjection = Builders<Captain>.Projection
                .Include(c => c.Uid)
                .Include(c => c.Token)
                .Include(c => c.Language)
                .Include(c => c.EnableNotifications);

            var captainsRepository = serviceProvider.GetService<IDatabaseRepository<Captain>>();

            Captain captain = await captainsRepository.GetOneAsync(captainFilter);

            if (captain?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.CaptainNewOrderChatMessageEvent },
                    { Notifications.Data, await JsonConvertUtils.SerializeAsync(chatMessage) },
                    { Notifications.Uid, captain.Uid.ToString() }
                };

                var backgroundServiceLocalizer = serviceProvider.GetService<IStringLocalizer<BackgroundServicesResources>>();

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = backgroundServiceLocalizer["appName"],
                    EnglishTitle = backgroundServiceLocalizer["appName"],
                    ArabicMessage = string.Format(backgroundServiceLocalizer["newCaptainMessageAr"], client.Name),
                    EnglishMessage = string.Format(backgroundServiceLocalizer["newCaptainMessageEn"], client.Name),
                    Link = null,
                    Data = dataPayload,
                    IsRead = false,
                    Time = DateTime.UtcNow
                };

                var notificationStorage = serviceProvider.GetService<INotificationStorageService>();

                BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(captain.Id, appNotification));

                if (!string.IsNullOrWhiteSpace(captain?.Token))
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

                    var notificationService = serviceProvider.GetService<INotificationService>();

                    BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(notificationPayload, dataPayload, captain.Token, null, null));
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

        [HttpGet]
        public async Task<JsonResult> GetCancellationReasons([FromServices] IDatabaseRepository<ClientOrderCancellationReason> deletionReasonsRepository)
        {
            List<ClientOrderCancellationReason> cancellationReasons = await deletionReasonsRepository.GetAllAsync();

            ApiResponse apiResponse;

            if (cancellationReasons.Count > 0)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    ArrayData = cancellationReasons
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderCancellationReasonNotFound,
                    Messages = new() { localizer["errorOrderCancellationNotAvailable"] }
                };
            }

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> CancelOrder([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] ClientCancelOrderModel Model,
            [FromServices] IDatabaseRepository<ClientOrderCancellationReason> cancellationReasonsRepository,
            [FromServices] GrubtechApiService grubtechApiService,
            [FromServices] INotificationService notificationService,
            [FromServices] IRedisStorageRepository redis,
            [FromServices] CITCService citcService)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> captainFilter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(captainFilter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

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
                .Include(o => o.OrderStatus)
                .Include(o => o.PaymentMethod)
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

            if (order.ClientId != client.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherClientOrder,
                    Messages = new() { localizer["errorOtherClientOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.OrderStatus != OrderStatus.Confirmed && order.OrderStatus != OrderStatus.NoCaptainsFound)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[Order.GetOrderStatusDescription(order.OrderStatus)] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.PaymentMethod != null && order.PaymentMethod != PaymentMethod.Cash)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.ContactSupportToCancelOrder,
                    Messages = new() { localizer["errorContactSupportToCancelOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            orderFilter = o => o.Id == order.Id && o.CaptainId == null
                 && (o.OrderStatus == OrderStatus.Confirmed || o.OrderStatus == OrderStatus.NoCaptainsFound);

            OrderCancellationReason orderCancellationReason;

            if (Model.CancellationReasonId != null)
            {
                FilterDefinition<ClientOrderCancellationReason> cancellationReasonFilter = Builders<ClientOrderCancellationReason>.Filter.Eq(co => co.Id, new ObjectId(Model.CancellationReasonId));

                ClientOrderCancellationReason cancellationReason = await cancellationReasonsRepository.GetOneAsync(cancellationReasonFilter);

                if (cancellationReason == null)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.OrderCancellationReasonNotFound,
                        Messages = new() { localizer["errorInvalidCancellationReason"] }
                    };

                    return new JsonResult(apiResponse);
                }

                orderCancellationReason = cancellationReason;
            }
            else
            {
                orderCancellationReason = null;
            }

            OrderCancellation cancellation = new OrderCancellation()
            {
                CancellationReason = orderCancellationReason,
                OtherCancellationReason = Model.OtherCancellationReason,
                CancellationTime = DateTime.UtcNow
            };

            UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                .Set(o => o.OrderStatus, OrderStatus.CanceledByClient)
                .Set(o => o.OrderCancellation, cancellation);

            DatabaseOperationResult operation = await ordersRepository.UpdateOneAsync(orderFilter, orderUpdate);

            if (!operation.Result)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

            }

            if (order.OrdersReceivingPlatform == BranchOrdersReceivingPlatform.Grubtech)
            {
                BackgroundJob.Enqueue(() => grubtechApiService.CancelOrder(orderObjectId, cancellation));
            }

            if (order.OrderDispatch.Captains.Any())
            {
                //Hide order from captains
                Dictionary<string, string> captainsDataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.ClientCancelledOrderEvent },
                    { Notifications.Data, order.Id.ToString() },
                };

                List<string> captains = order.OrderDispatch.Captains.Select(c => c.Token).ToList();

                BackgroundJob.Enqueue(() => notificationService.NotifyCaptainsAsync(null, captainsDataPayload, captains, null, null));
            }

            bool sendOrderToCITC = (bool)await redis.GetRedisValueAsync(nameof(SettingsViewModel.AllowSendingOrdersToCITC), false);

            if (sendOrderToCITC)
            {
                BackgroundJob.Enqueue(() => citcService.CancelOrder(order.Id));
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
            [FromBody] ClientRateModel Model,
            [FromServices] IOrdersTransactionalRepository transactionalRepository)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> clientFilter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(clientFilter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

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
                .Include(o => o.OrderStatus);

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

            if (order.ClientId != client.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherClientOrder,
                    Messages = new() { localizer["errorOtherClientOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.OrderStatus != OrderStatus.CaptainDroppedOff)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[Order.GetOrderStatusDescription(order.OrderStatus)] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.StoreId != null && Model.StoreRating == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new() { localizer["errorStoreRatingRequired"] }
                };

                return new JsonResult(apiResponse);
            }

            DatabaseOperationResult operationResult = await transactionalRepository.ClientFinishOrder(order, Model);

            if (operationResult.Result)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };
            }

            return new JsonResult(apiResponse);
        }
    }
}
