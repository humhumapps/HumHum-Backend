using Hangfire;
using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Captains.Orders;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.Services;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Admins.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.CaptainsManagement.Controllers
{
    [Area("CaptainsManagement")]
    //[AllowAnonymous]
    [Authorize(AuthenticationSchemes = Global.ManagersScheme, Policy = Global.ManagerPolicy)]
    public class OrdersController : Controller
    {
        private readonly IDatabaseRepository<Order> ordersRepository;
        private readonly IDatabaseRepository<Captain> captainsRepository;
        private readonly IRedisStorageRepository settingsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        public OrdersController(IDatabaseRepository<Order> ordersRepository,
            IDatabaseRepository<Captain> captainsRepository,
            IRedisStorageRepository settingsRepository,
            IStringLocalizer<SharedResource> localizer)
        {
            this.ordersRepository = ordersRepository;
            this.captainsRepository = captainsRepository;
            this.settingsRepository = settingsRepository;
            this.localizer = localizer;
        }

        [HttpPost]
        [ModelFilter]
        public async Task<JsonResult> SendOrder([FromHeader] string Id,
            [FromBody] TransferOrderViewModel Model,
            [FromServices] IAccountService accountService,
            [FromServices] IDatabaseRepository<Client> clientsRepository,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer,
            [FromServices] INotificationService notificationService,
            [FromServices] INotificationStorageService notificationStorage)
        {
            ObjectId captainObjectId = new ObjectId(Model.CaptainId);

            ObjectId companyId = new ObjectId(Id);

            Expression<Func<Captain, bool>> captainFilter = c => c.Id == captainObjectId && c.CompanyId == companyId;

            Captain captain = await captainsRepository.GetOneAsync(captainFilter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            ApiResponse apiResponse;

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
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.FreezedCaptainAccount,
                    Messages = new() { localizer["errorReachedFeesLimit"] }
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
                        Messages = new() { localizer[errorMessage] }
                    };

                    return new JsonResult(apiResponse);
                }
            }

            ObjectId orderObjectId = new ObjectId(Model.OrderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            /*            ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                            .Include(o => o.ClientId)
                            .Include(o => o.CaptainId)
                            .Include(o => o.EmployeeId)
                            .Include(o => o.Products)
                            .Include(o => o.OrderStatus)
                            .Include(o => o.OrderDispatch);*/

            Order order = await ordersRepository.GetOneAsync(orderFilter);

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
                string errorMessage = Order.GetOrderStatusDescription(order.OrderStatus);

                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[errorMessage] }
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
                    Code = ApiCodes.ClientNotFound,
                    Messages = new() { localizer["errorClientNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            Expression<Func<Order, bool>> orderUpdateFilter = o => o.Id == order.Id && o.OrderStatus == OrderStatus.Confirmed;

            CaptainDispatchInfo captainInfo = new CaptainDispatchInfo()
            {
                Id = captain.Id,
                Token = captain.Token,
                Uid = captain.Uid,
                Language = captain.Language,
                EnableNotifications = captain.EnableNotifications,
                Location = captain.Location,
                LastLocationUpdate = captain.LastLocationUpdate,
                SentTime = DateTime.UtcNow
            };

            order.OrderDispatch.Captains.Add(captainInfo);

            order.OrderDispatch.Captains = order.OrderDispatch.Captains.DistinctBy(sc => sc.Id).ToList();

            CaptainOrderTransfer orderTransfer = new CaptainOrderTransfer()
            {
                Id = ObjectId.GenerateNewId(),
                CaptainId = captain.Id,
                TransferTime = DateTime.UtcNow
            };

            order.OrderDispatch.Transfers.Add(orderTransfer);

            UpdateDefinition<Order> orderDispatchUpdate = Builders<Order>.Update
                .Set(o => o.OrderDispatch, order.OrderDispatch);

            DatabaseOperationResult operationResult = await ordersRepository.UpdateOneAsync(orderUpdateFilter, orderDispatchUpdate);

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

            DateTime utcNow = DateTime.UtcNow;

            Dictionary<string, string> dataPayload = new Dictionary<string, string>
            {
                { Notifications.Event, Notifications.NewOrderEvent },
                { Parameters.OrderId, order.Id.ToString() },
                { Parameters.SendTime, utcNow.ToString("o", CultureInfo.InvariantCulture) },
            };

            double distanceInKms = order.Distance / 1000;

            string newOrderMessageAr = string.Format(backgroundServicesLocalizer["newTransferredOrderAr"], order.PickUpLocation.Name, order.CaptainPayment, backgroundServicesLocalizer["currencySymbolAr"], distanceInKms, backgroundServicesLocalizer["kilometerAr"]);

            string newOrderMessageEn = string.Format(backgroundServicesLocalizer["newTransferredOrderEn"], order.PickUpLocation.Name, order.CaptainPayment, backgroundServicesLocalizer["currencySymbolEn"], distanceInKms, backgroundServicesLocalizer["kilometerEn"]);

            AppNotification appNotification = new AppNotification()
            {
                ArabicTitle = backgroundServicesLocalizer["appName"],
                EnglishTitle = backgroundServicesLocalizer["appName"],
                ArabicMessage = newOrderMessageAr,
                EnglishMessage = newOrderMessageEn,
                Data = dataPayload,
                IsRead = false,
                Time = utcNow
            };

            BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(captain.Id, appNotification));

            if (captain.Language == Application.EnglishLanguage)
            {
                NotificationPayload englishNotificationPayload = new NotificationPayload()
                {
                    Title = appNotification.EnglishTitle,
                    Body = appNotification.EnglishMessage,
                    Sound = Notifications.SoundFileName
                };

                BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(englishNotificationPayload, dataPayload, captain.Token, null, null));

            }
            else
            {
                NotificationPayload arabicNotificationPayload = new NotificationPayload()
                {
                    Title = appNotification.ArabicTitle,
                    Body = appNotification.ArabicMessage,
                    Sound = Notifications.SoundFileName
                };

                BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(arabicNotificationPayload, dataPayload, captain.Token, null, null));
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [ModelFilter]
        public async Task<JsonResult> TransferOrder([FromHeader] string Id,
            [FromBody] TransferOrderViewModel Model,
            [FromServices] IAccountService accountService,
            [FromServices] IDatabaseRepository<Client> clientsRepository,
            [FromServices] IOrdersTransactionalRepository transactionalRepository,
            [FromServices] GrubtechApiService grubtechApiService,
            [FromServices] EssalyService essalyService,
            [FromServices] IDatabaseRepository<Employee> employeesRepository,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer,
            [FromServices] INotificationService notificationService,
            [FromServices] INotificationStorageService notificationStorage,
            [FromServices] ILogger<OrdersController> logger)
        {
            ObjectId captainObjectId = new ObjectId(Model.CaptainId);

            ObjectId companyId = new ObjectId(Id);

            Expression<Func<Captain, bool>> captainFilter = c => c.Id == captainObjectId && c.CompanyId == companyId;

            Captain captain = await captainsRepository.GetOneAsync(captainFilter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            ApiResponse apiResponse;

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
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.FreezedCaptainAccount,
                    Messages = new() { localizer["errorReachedFeesLimit"] }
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
                        Messages = new() { localizer[errorMessage] }
                    };

                    return new JsonResult(apiResponse);
                }
            }

            ObjectId orderObjectId = new ObjectId(Model.OrderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            /*            ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                            .Include(o => o.ClientId)
                            .Include(o => o.CaptainId)
                            .Include(o => o.EmployeeId)
                            .Include(o => o.Products)
                            .Include(o => o.OrderStatus);*/

            Order order = await ordersRepository.GetOneAsync(orderFilter);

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
                string errorMessage = Order.GetOrderStatusDescription(order.OrderStatus);

                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[errorMessage] }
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

            RecurringJobUtils.DeleteRecurringJob(order.Id.ToString(), logger);

            if (order.EmployeeId != null)
            {
                BackgroundJob.Enqueue(() => essalyService.SendOrderToEssaly(order.Id));
            }

            if (captain.EnableNotifications)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.TransferredOrderToCaptain },
                    { Notifications.Uid, captain.Uid?.ToString() }
                };

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = backgroundServicesLocalizer["appName"],
                    EnglishTitle = backgroundServicesLocalizer["appName"],
                    ArabicMessage = backgroundServicesLocalizer["transferredOrderAr"],
                    EnglishMessage = backgroundServicesLocalizer["transferredOrderEn"],
                    Link = null,
                    Data = dataPayload,
                    IsRead = false,
                    Time = DateTime.UtcNow
                };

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

                    BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(notificationPayload, dataPayload, captain.Token, null, null));
                }
            }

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

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [ModelFilter]
        public async Task<JsonResult> ChangeCaptain([FromHeader] string Id,
            [FromBody] TransferOrderViewModel Model,
            [FromServices] IAccountService accountService,
            [FromServices] IOrdersTransactionalRepository transactionalRepository,
            [FromServices] GrubtechApiService grubtechApiService,
            [FromServices] IDatabaseRepository<Employee> employeesRepository,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer,
            [FromServices] INotificationService notificationService,
            [FromServices] INotificationStorageService notificationStorage,
            [FromServices] ILogger<OrdersController> logger)
        {
            ObjectId captainObjectId = new ObjectId(Model.CaptainId);

            ObjectId companyId = new ObjectId(Id);

            Expression<Func<Captain, bool>> captainFilter = c => c.Id == captainObjectId && c.CompanyId == companyId;

            Captain captain = await captainsRepository.GetOneAsync(captainFilter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            ApiResponse apiResponse;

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
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.FreezedCaptainAccount,
                    Messages = new() { localizer["errorReachedFeesLimit"] }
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
                        Messages = new() { localizer[errorMessage] }
                    };

                    return new JsonResult(apiResponse);
                }
            }

            ObjectId orderObjectId = new ObjectId(Model.OrderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            Order order = await ordersRepository.GetOneAsync(orderFilter);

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

            if (order.CaptainId == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderHasNoCaptain,
                    Messages = new() { localizer["errorOrderHasNoCaptain"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.OrderStatus != OrderStatus.AcceptedByCaptain && order.OrderStatus != OrderStatus.CaptainPickedUp)
            {
                string errorMessage = Order.GetOrderStatusDescription(order.OrderStatus);

                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[errorMessage] }
                };

                return new JsonResult(apiResponse);
            }

            DatabaseOperationResult operation = await transactionalRepository.ChangeCaptain(order, captain);

            bool isSuccess = operation.Result && operation.IsModified;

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

            RecurringJobUtils.DeleteRecurringJob(order.Id.ToString(), logger);

            if (captain.EnableNotifications)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.TransferredOrderToCaptain },
                    { Notifications.Uid, captain.Uid?.ToString() }
                };

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = backgroundServicesLocalizer["appName"],
                    EnglishTitle = backgroundServicesLocalizer["appName"],
                    ArabicMessage = backgroundServicesLocalizer["transferredOrderAr"],
                    EnglishMessage = backgroundServicesLocalizer["transferredOrderEn"],
                    Link = null,
                    Data = dataPayload,
                    IsRead = false,
                    Time = DateTime.UtcNow
                };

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

                    BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(notificationPayload, dataPayload, captain.Token, null, null));
                }
            }

            if (order.OrdersReceivingPlatform == BranchOrdersReceivingPlatform.Grubtech)
            {
                BackgroundJob.Enqueue(() => grubtechApiService.DriverAssignedToOrder(order.Id, captain, DateTime.UtcNow));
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

            captainFilter = c => c.Id == order.CaptainId;

            ProjectionDefinition<Captain, AccountNotificationInfo> captainProjection = Builders<Captain>.Projection.As<AccountNotificationInfo>();

            AccountNotificationInfo oldCaptain = await captainsRepository.GetOneAsAsync(captainFilter, captainProjection);

            if (oldCaptain?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.ChangedOrderCaptain },
                    { Parameters.OrderId, order.Id.ToString() },
                    { Notifications.Uid, oldCaptain.Uid?.ToString() }
                };

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = backgroundServicesLocalizer["appName"],
                    EnglishTitle = backgroundServicesLocalizer["appName"],
                    ArabicMessage = string.Format(backgroundServicesLocalizer["changedOrderCaptainAr"], order.SerialNumber),
                    EnglishMessage = string.Format(backgroundServicesLocalizer["changedOrderCaptainEn"], order.SerialNumber),
                    Link = null,
                    Data = dataPayload,
                    IsRead = false,
                    Time = DateTime.UtcNow
                };

                BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(oldCaptain.Id, appNotification));

                if (!string.IsNullOrWhiteSpace(oldCaptain?.Token))
                {
                    NotificationPayload notificationPayload;

                    if (oldCaptain.Language == Application.EnglishLanguage)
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

                    BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(notificationPayload, dataPayload, oldCaptain.Token, null, null));
                }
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
