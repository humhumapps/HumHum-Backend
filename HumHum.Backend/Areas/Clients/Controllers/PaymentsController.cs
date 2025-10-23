using Hangfire;
using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Clients.Payments;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.Services;
using HumHum.Backend.ViewModels.Admins;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Clients.Controllers
{
    [Area("Clients")]
    [Authorize(AuthenticationSchemes = Global.ClientsScheme, Policy = Global.ClientPolicy, Roles = Global.ClientRole)]
    public class PaymentsController : Controller
    {
        private readonly IDatabaseRepository<Client> clientsRepository;
        private readonly IDatabaseRepository<Order> ordersRepository;
        private readonly IAccountService accountService;
        private readonly UrwayPaymentService paymentService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public PaymentsController(IDatabaseRepository<Client> clientsRepository, IDatabaseRepository<Order> ordersRepository, IAccountService accountService, UrwayPaymentService paymentService, IStringLocalizer<SharedResource> localizer)
        {
            this.clientsRepository = clientsRepository;
            this.ordersRepository = ordersRepository;
            this.accountService = accountService;
            this.paymentService = paymentService;
            this.localizer = localizer;
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> StartPayment([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] StartClientPaymentModel Model, [FromServices] IDatabaseRepository<Captain> captainsRepository,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer,
            [FromServices] INotificationStorageService notificationStorage,
            [FromServices] INotificationService notificationService,
            [FromServices] IOptions<ServerConfiguration> serverConfiguration)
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

            ObjectId orderObjectId = new ObjectId(Model.OrderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                .Include(o => o.ClientId)
                .Include(o => o.CaptainId)
                .Include(o => o.StoreId)
                .Include(o => o.ProductsPrice)
                .Include(o => o.OrderStatus)
                .Include(o => o.PaymentMethod)
                .Include(o => o.NetAmount);

            Order order = await ordersRepository.GetOneAsync(orderFilter, orderProjection);

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new List<string>() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.ClientId != client.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherClientOrder,
                    Messages = new List<string>() { localizer["errorOtherClientOrder"] }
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

            if (order.PaymentMethod != null && order.PaymentMethod != PaymentMethod.Cash)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AlreadyPaidForOrder,
                    Messages = new List<string>() { localizer["errorAlreadyPaidForOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            orderFilter = o => o.Id == orderObjectId && o.ClientId == client.Id
                && (o.PaymentMethod == null || o.PaymentMethod == PaymentMethod.Cash);

            UpdateDefinition<Order> orderUpdate;

            string targetUrl, checkoutId, finalizePaymentUrl;

            if (Model.IsCash)
            {
                orderUpdate = Builders<Order>.Update
                    .Set(o => o.PaymentMethod, PaymentMethod.Cash)
                    .Set(o => o.ClientOrderPaymentStatus, ClientOrderPaymentStatus.CashPayment);

                targetUrl = null;
                checkoutId = null;
                finalizePaymentUrl = null;
            }
            else
            {
                finalizePaymentUrl = string.Format(CultureInfo.InvariantCulture, "{0}/Clients/FinalizePayment?orderId={1}", serverConfiguration.Value.WebsiteUrl, order.Id);

                UrwayPaymentReponse paymentApiResponse = await paymentService.PerformPaymentApiAction(UrwayPaymentRequest.PurchaseAction, order.Id, order.NetAmount, udf2: finalizePaymentUrl);

                if (paymentApiResponse == null)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.UnknownError,
                        Messages = new() { localizer["errorPaymentGeneral"] }
                    };

                    return new JsonResult(apiResponse);
                }

                bool isSuccess = !string.IsNullOrWhiteSpace(paymentApiResponse.TargetUrl)
                    && !string.IsNullOrWhiteSpace(paymentApiResponse.PayId);

                if (!isSuccess)
                {
                    string localizedError = string.Format(localizer["errorPaymentGeneralWithCode"], paymentApiResponse?.ResponseCode);

                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.UnknownError,
                        Messages = new() { localizedError }
                    };

                    return new JsonResult(apiResponse);
                }

                PaymentDetails paymentDetails = new PaymentDetails()
                {
                    PaymentGateway = PaymentGateway.URWay,
                    PaymentGatewayResponse = paymentApiResponse,
                    PaymentTime = DateTime.UtcNow,
                };

                orderUpdate = Builders<Order>.Update
                    .Set(o => o.PaymentDetails, paymentDetails);

                targetUrl = paymentApiResponse.TargetUrl;
                checkoutId = paymentApiResponse.PayId;
            }

            DatabaseOperationResult operationResult = await ordersRepository.UpdateOneAsync(orderFilter, orderUpdate);

            bool isSaved = operationResult.Result && operationResult.IsModified;

            if (!isSaved)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorPaymentGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            if (Model.IsCash)
            {
                Expression<Func<Captain, bool>> captainFilter = c => c.Id == order.CaptainId;

                ProjectionDefinition<Captain, AccountNotificationInfo> captainProjection = Builders<Captain>.Projection
                    .As<AccountNotificationInfo>();

                AccountNotificationInfo captainInfo = await captainsRepository.GetOneAsAsync(captainFilter, captainProjection);

                if (captainInfo?.EnableNotifications == true)
                {
                    Dictionary<string, string> dataPayload = new Dictionary<string, string>
                    {
                        { Notifications.Event, Notifications.ClientPaidForTheOrderEvent },
                        { Notifications.Uid, captainInfo.Uid.ToString() }
                    };

                    AppNotification appNotification = new AppNotification()
                    {
                        ArabicTitle = backgroundServicesLocalizer["appName"],
                        EnglishTitle = backgroundServicesLocalizer["appName"],
                        ArabicMessage = string.Format(backgroundServicesLocalizer["clientChoseCashAr"], client.Name),
                        EnglishMessage = string.Format(backgroundServicesLocalizer["clientChoseCashEn"], client.Name),
                        Link = null,
                        Data = dataPayload,
                        IsRead = false,
                        Time = DateTime.UtcNow
                    };

                    BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(captainInfo.Id, appNotification));

                    if (!string.IsNullOrWhiteSpace(captainInfo?.Token))
                    {
                        NotificationPayload notificationPayload;

                        if (captainInfo.Language == Application.EnglishLanguage)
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

                        BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(notificationPayload, dataPayload, captainInfo.Token, null, null));
                    }
                }
            }

            string checkoutUrl = string.Format(CultureInfo.InvariantCulture, "{0}?paymentid={1}",
               targetUrl, checkoutId);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Values = new() {
                    { Parameters.CheckoutUrl, checkoutUrl },
                    { Parameters.FinalizePaymentUrl, finalizePaymentUrl }
                }
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> ConfirmOrderPayment([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] ConfirmOrderPaymentModel Model,
            [FromServices] IRedisStorageRepository redis,
            [FromServices] IDatabaseRepository<Store> storesRepository,
            [FromServices] IOrdersTransactionalRepository transactionalRepository,
            [FromServices] IOrdersGateaway ordersGateaway,
            [FromServices] IOptions<ServerConfiguration> serverConfiguration)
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

            FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Where(o => o.ClientId == client.Id && (o.OrderStatus == OrderStatus.Confirmed
                || o.OrderStatus == OrderStatus.AcceptedByCaptain || o.OrderStatus == OrderStatus.CaptainPickedUp));

            long ongoingOrdersCount = await ordersRepository.CountAsync(orderFilter);

            int clientOngoingOrdersLimit = (int)await redis.GetRedisValueAsync(nameof(SettingsViewModel.ClientOngoingOrdersLimit), 2);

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

            ObjectId orderObjectId = new ObjectId(Model.OrderId);

            orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderObjectId);

            ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                .Include(o => o.ClientId)
                .Include(o => o.CaptainId)
                .Include(o => o.StoreId)
                .Include(o => o.ExternalBranchId)
                .Include(o => o.EmployeeId)
                .Include(o => o.Cart)
                .Include(o => o.ProductsPrice)
                .Include(o => o.OrderStatus)
                .Include(o => o.PaymentMethod)
                .Include(o => o.NetAmount)
                .Include(o => o.Coupon)
                .Include(o => o.Offer)
                .Include(o => o.OrdersReceivingPlatform);

            Order order = await ordersRepository.GetOneAsync(orderFilter, orderProjection);

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new List<string>() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.ClientId != client.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherClientOrder,
                    Messages = new List<string>() { localizer["errorOtherClientOrder"] }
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

            if (order.PaymentMethod != null || order.OrderStatus != OrderStatus.UnConfirmed)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AlreadyPaidForOrder,
                    Messages = new List<string>() { localizer["errorAlreadyPaidForOrder"] }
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

            /*            if (Model.IsCash && order.EmployeeId != null && order.NetAmount > 100M)
                        {
                            apiResponse = new ApiResponse()
                            {
                                Error = true,
                                Code = ApiCodes.CashIsNotAvailable,
                                Messages = new List<string>() { localizer["errorCashIsNotAvailable"].Value }
                            };

                            return new JsonResult(apiResponse);
                        }*/

            orderFilter = Builders<Order>.Filter.Where(o => o.Id == orderObjectId && o.ClientId == client.Id && o.OrderStatus == OrderStatus.UnConfirmed
                && (o.PaymentMethod == null || o.PaymentMethod == PaymentMethod.Cash));

            UpdateDefinition<Order> orderUpdate;

            DatabaseOperationResult operationResult;

            if (Model.IsCash)
            {
                operationResult = await transactionalRepository.ConfirmCartOrder(order, PaymentMethod.Cash, Model.Note);

                if (!operationResult.Result || !operationResult.IsModified)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.UnknownError,
                        Messages = new() { localizer["errorGeneral"] }
                    };

                    return new JsonResult(apiResponse);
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

            string finalizePaymentUrl = string.Format(CultureInfo.InvariantCulture, "{0}/Website/Clients/ConfirmOrder?orderId={1}",
                serverConfiguration.Value.WebsiteUrl, order.Id);

            UrwayPaymentReponse paymentApiResponse = await paymentService.PerformPaymentApiAction(UrwayPaymentRequest.PurchaseAction, order.Id, order.NetAmount, udf2: finalizePaymentUrl);

            if (paymentApiResponse == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorPaymentGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            bool isSuccess = !string.IsNullOrWhiteSpace(paymentApiResponse.TargetUrl)
                && !string.IsNullOrWhiteSpace(paymentApiResponse.PayId);

            if (!isSuccess)
            {
                string localizedError = string.Format(localizer["errorPaymentGeneralWithCode"], paymentApiResponse?.ResponseCode);

                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizedError }
                };

                return new JsonResult(apiResponse);
            }

            PaymentDetails paymentDetails = new PaymentDetails()
            {
                PaymentGateway = PaymentGateway.URWay,
                PaymentGatewayResponse = paymentApiResponse,
                PaymentTime = DateTime.UtcNow,
            };

            orderUpdate = Builders<Order>.Update
                .Set(o => o.PaymentDetails, paymentDetails);

            orderUpdate = orderUpdate.Set(o => o.Note, Model.Note);

            operationResult = await ordersRepository.UpdateOneAsync(orderFilter, orderUpdate);

            bool isSucess = operationResult.Result && operationResult.IsModified;

            if (!isSucess)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorPaymentGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            string checkoutUrl = string.Format(CultureInfo.InvariantCulture, "{0}?paymentid={1}",
               paymentApiResponse.TargetUrl, paymentApiResponse.PayId);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Values = new() {
                    { Parameters.CheckoutUrl, checkoutUrl },
                    { Parameters.FinalizePaymentUrl, finalizePaymentUrl }
                }
            };

            return new JsonResult(apiResponse);
        }
    }
}
