using Hangfire;
using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.Services;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Admins.Orders;
using HumHum.Backend.ViewModels.Managers;
using HumHum.Backend.ViewModels.Managers.Orders;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Managers.Pages.Orders
{
    public class OrderDetailsModel : PageModel
    {
        private readonly IDatabaseRepository<Company> companiesRepository;
        private readonly IDatabaseRepository<CaptainOrderCancellationReason> captainsReasonsRepository;
        private readonly IDatabaseRepository<ClientOrderCancellationReason> clientsReasonsRepository;
        private readonly IComplexQueriesRepository complexRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        public GeoConfiguration GeoConfiguration { get; set; }

        [FromQuery(Name = "id")]
        public string Id { get; set; } = "";

        public ManagerOrderDetailsViewModel ViewModel { get; set; }

        [BindProperty]
        public CancelOrderViewModel CancelOrderViewModel { get; set; }

        [BindProperty]
        public CaptainDispatchInfoViewModel CaptainDispatchInfoViewModel { get; set; }

        public List<CaptainOrderCancellationReason> CaptainsReasons;

        public List<ClientOrderCancellationReason> ClientsReasons;

        public CompanyManager LoggedInManager { get; set; }

        public CompanyManager Manager { get; set; }

        public OrderDetailsModel(IDatabaseRepository<Company> companiesRepository,
            IDatabaseRepository<CaptainOrderCancellationReason> captainsReasonsRepository,
            IDatabaseRepository<ClientOrderCancellationReason> clientsReasonsRepository,
            IComplexQueriesRepository complexRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.companiesRepository = companiesRepository;
            this.captainsReasonsRepository = captainsReasonsRepository;
            this.clientsReasonsRepository = clientsReasonsRepository;
            this.complexRepository = complexRepository;
            this.localizer = localizer;

            var claims = httpContext.HttpContext.User;

            LoggedInManager = new CompanyManager()
            {
                Id = new ObjectId(claims.FindFirst(Const.Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                ManagerEmail = claims.FindFirst(ClaimTypes.Email).Value
            };
        }

        public async Task<IActionResult> OnGet([FromServices] IOptions<GeoConfiguration> geoConfiguration)
        {
            FilterDefinition<Company> companyFilter = Builders<Company>.Filter.Eq(a => a.Id, LoggedInManager.Id);

            ProjectionDefinition<Company, CompanyManager> projection = Builders<Company>.Projection.As<CompanyManager>();

            Manager = await companiesRepository.GetOneAsAsync(companyFilter, projection);

            GeoConfiguration = geoConfiguration.Value;

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Orders/Index", new { area = "Managers" });
            }

            ObjectId orderId = new ObjectId(Id);

            FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Where(o => o.Id == orderId && o.CaptainsCompanyId == LoggedInManager.Id);

            ViewModel = await complexRepository.GetManagerOrderDetailsViewModel(orderFilter);

            if (ViewModel == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorOrderNotFound"],
                    TargetArea = "Managers",
                    TargetPage = "Orders/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            SortDefinition<CaptainOrderCancellationReason> captainsReasonsSort
                = Builders<CaptainOrderCancellationReason>.Sort.Ascending(co => co.Position);

            CaptainsReasons = await captainsReasonsRepository.GetAllAsync(sort: captainsReasonsSort);

            SortDefinition<ClientOrderCancellationReason> clientsReasonsSort
                = Builders<ClientOrderCancellationReason>.Sort.Ascending(co => co.Position);

            ClientsReasons = await clientsReasonsRepository.GetAllAsync(sort: clientsReasonsSort);

            return Page();
        }

        public async Task<JsonResult> OnPostCancelOrder([FromServices] IServiceProvider serviceProvider,
            [FromServices] IDatabaseRepository<Order> ordersRepository,
            [FromServices] IOrdersTransactionalRepository ordersTransactionalRepository,
            [FromServices] IDatabaseRepository<Client> clientsRepository,
            [FromServices] IDatabaseRepository<Captain> captainsRepository,
            [FromServices] GrubtechApiService grubtechApiService,
            [FromServices] IClientRefundService refundService,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer,
            [FromServices] INotificationStorageService notificationStorage,
            [FromServices] INotificationService notificationService,
            [FromServices] IDatabaseRepository<Employee> employeesRepository,
            [FromServices] IRedisStorageRepository redis,
            [FromServices] CITCService citcService,
            [FromServices] ILogger<OrderDetailsModel> logger)
        {
            var validationContext = new ValidationContext(CancelOrderViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId orderObjectId = new ObjectId(CancelOrderViewModel.OrderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                .Include(o => o.ClientId)
                .Include(o => o.CaptainId)
                .Include(o => o.EmployeeId)
                .Include(o => o.SerialNumber)
                .Include(o => o.OrderStatus)
                .Include(o => o.Coupon)
                .Include(o => o.Offer)
                .Include(o => o.PaymentMethod)
                .Include(o => o.OrdersReceivingPlatform);

            Order order = await ordersRepository.GetOneAsync(orderFilter, orderProjection);

            if (order == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorOrderNotFound" , localizer["errorOrderNotFound"].Value }
                };

                return new JsonResult(response);
            }

            if (order.OrderStatus != OrderStatus.Confirmed && order.OrderStatus != OrderStatus.AcceptedByCaptain
                && order.OrderStatus != OrderStatus.CaptainPickedUp && order.OrderStatus != OrderStatus.NoCaptainsFound)
            {
                string errorMessage = Order.GetOrderStatusDescription(order.OrderStatus);

                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { errorMessage , localizer[errorMessage].Value }
                };

                return new JsonResult(response);
            }

            OrderCancellationReason cancellationReason;

            if (CancelOrderViewModel.CancellationReasonId != null)
            {
                if (CancelOrderViewModel.AccountType == AccountType.Captain)
                {
                    FilterDefinition<CaptainOrderCancellationReason> cancellationReasonFilter = Builders<CaptainOrderCancellationReason>.Filter.Eq(co => co.Id, new ObjectId(CancelOrderViewModel.CancellationReasonId));

                    cancellationReason = await captainsReasonsRepository.GetOneAsync(cancellationReasonFilter);
                }
                else
                {
                    FilterDefinition<ClientOrderCancellationReason> cancellationReasonFilter = Builders<ClientOrderCancellationReason>.Filter.Eq(co => co.Id, new ObjectId(CancelOrderViewModel.CancellationReasonId));

                    cancellationReason = await clientsReasonsRepository.GetOneAsync(cancellationReasonFilter);
                }

                if (cancellationReason == null)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                        { nameof(CancelOrderViewModel.CancellationReasonId) , localizer["errorInvalidCancellationReason"].Value }
                    };

                    return new JsonResult(response);
                }
            }
            else
            {
                cancellationReason = null;
            }

            OrderCancellation cancellation = new OrderCancellation()
            {
                CancellationReason = cancellationReason,
                OtherCancellationReason = CancelOrderViewModel.OtherCancellationReason,
                CancellationTime = DateTime.UtcNow
            };

            DatabaseOperationResult operation = await ordersTransactionalRepository.CancelOrder(order, CancelOrderViewModel, cancellation);

            if (!operation.Result)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral" , localizer["errorGeneral"].Value }
                };

                return new JsonResult(response);
            }

            if (order.OrdersReceivingPlatform == BranchOrdersReceivingPlatform.Grubtech)
            {
                BackgroundJob.Enqueue(() => grubtechApiService.CancelOrder(orderObjectId, cancellation));
            }

            Expression<Func<Client, bool>> clientFilter = c => c.Id == order.ClientId;

            ProjectionDefinition<Client, AccountNotificationInfo> clientProjection = Builders<Client>.Projection
                .As<AccountNotificationInfo>();

            AccountNotificationInfo clientInfo = await clientsRepository.GetOneAsAsync(clientFilter, clientProjection);

            string orderEvent = CancelOrderViewModel.AccountType == AccountType.Client ? Notifications.ClientCancelledOrderEvent
                : Notifications.CaptainCancelledOrderEvent;

            Dictionary<string, string> dataPayload = new Dictionary<string, string>
            {
                { Notifications.Event, orderEvent },
                { Notifications.Data, order.Id.ToString() },
                { Notifications.Uid, clientInfo?.Uid.ToString() }
            };

            bool hasRefund = order.PaymentMethod != null && order.PaymentMethod != PaymentMethod.Cash;

            if (hasRefund)
            {
                string refundJobId = $"refund_{order.Id}";

                RecurringJobUtils.AddOrUpdateThenTrigger(refundJobId, () => refundService.RefundClientAsync(order.Id.ToString()), Cron.MinuteInterval(3), logger, TimeZoneInfo.Local);
            }

            if (clientInfo?.EnableNotifications == true)
            {
                string message;

                if (hasRefund)
                {
                    message = "orderWasCancelledWithRefund";
                }
                else
                {
                    message = "orderWasCancelled";
                }

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = backgroundServicesLocalizer["appName"],
                    EnglishTitle = backgroundServicesLocalizer["appName"],
                    ArabicMessage = string.Format(backgroundServicesLocalizer[$"{message}Ar"], order.SerialNumber),
                    EnglishMessage = string.Format(backgroundServicesLocalizer[$"{message}En"], order.SerialNumber),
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

            if (order.CaptainId != null)
            {
                Expression<Func<Captain, bool>> captainFilter = c => c.Id == order.CaptainId;

                ProjectionDefinition<Captain, AccountNotificationInfo> captainProjeciton = Builders<Captain>.Projection
                    .As<AccountNotificationInfo>();

                AccountNotificationInfo captainInfo = await captainsRepository.GetOneAsAsync(captainFilter, captainProjeciton);

                if (captainInfo.EnableNotifications)
                {
                    dataPayload[Notifications.Uid] = captainInfo.Uid.ToString();

                    AppNotification appNotification = new AppNotification()
                    {
                        ArabicTitle = localizer["appName"],
                        EnglishTitle = localizer["appName"],
                        ArabicMessage = string.Format(backgroundServicesLocalizer["orderWasCancelledAr"], order.SerialNumber),
                        EnglishMessage = string.Format(backgroundServicesLocalizer["orderWasCancelledEn"], order.SerialNumber),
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

            if (order.EmployeeId != null && order.CaptainId != null)
            {
                Expression<Func<Employee, bool>> employeeFilter = e => e.Id == order.EmployeeId;

                ProjectionDefinition<Employee, AccountNotificationInfo> employeeProjeciton = Builders<Employee>.Projection
                    .As<AccountNotificationInfo>();

                AccountNotificationInfo employeeInfo = await employeesRepository.GetOneAsAsync(employeeFilter, employeeProjeciton);

                if (!string.IsNullOrWhiteSpace(employeeInfo?.Token))
                {
                    NotificationPayload notificationPayload;

                    if (employeeInfo.Language == Application.EnglishLanguage)
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = localizer["appName"],
                            Body = string.Format(backgroundServicesLocalizer["orderWasCancelledEn"], order.SerialNumber),
                            Sound = Notifications.SoundFileName,
                        };
                    }
                    else
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = localizer["appName"],
                            Body = string.Format(backgroundServicesLocalizer["orderWasCancelledAr"], order.SerialNumber),
                            Sound = Notifications.SoundFileName,
                        };
                    }

                    dataPayload[Notifications.Uid] = employeeInfo.Uid.ToString();

                    BackgroundJob.Enqueue(() => notificationService.NotifyEmployeeAsync(notificationPayload, dataPayload, employeeInfo.Token, null));
                }
            }

            bool sendOrderToCITC = (bool)await redis.GetRedisValueAsync(nameof(SettingsViewModel.AllowSendingOrdersToCITC), false);

            if (sendOrderToCITC)
            {
                BackgroundJob.Enqueue(() => citcService.CancelOrder(order.Id));
            }

            response.Result = true;

            return new JsonResult(response);
        }
    }
}
