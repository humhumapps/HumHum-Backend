using Hangfire;
using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Shared.Clients;
using HumHum.Backend.ViewModels.Shared.Transactions;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;
using X.PagedList;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Admins.Pages.Clients
{
    public class TransactionsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<Client> clientsRepository;
        private readonly ITransactionsRepository transactionsRepository;

        [FromQuery(Name = "id")]
        public string Id { get; set; } = "";

        [FromQuery(Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; } = 10;

        [FromQuery(Name = "from")]
        public DateTime? From { get; set; }

        [FromQuery(Name = "to")]
        public DateTime? To { get; set; }

        public Client Client { get; set; }

        [BindProperty(SupportsGet = true)]
        public AddClientPaymentViewModel AddClientPaymentViewModel { get; set; }

        [BindProperty(SupportsGet = true)]
        public AddClientDueViewModel AddClientDueViewModel { get; set; }

        public PagingViewModel<TransactionViewModel> ViewModel { get; set; }

        public TransactionsSummary Summary { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public TransactionsModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<Client> clientsRepository,
            ITransactionsRepository transactionsRepository,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.clientsRepository = clientsRepository;
            this.transactionsRepository = transactionsRepository;

            var claims = httpContext.HttpContext.User;

            LoggedInAdmin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Const.Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Const.Parameters.PhotoUrl).Value,
            };
        }

        public async Task<IActionResult> OnGet([FromServices] IStringLocalizer<SharedResource> localizer)
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.ClientsTransactionsPermission);

            if (isAuthorized != true)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorUnAuthorizedAccess"],
                    TargetArea = "Admins",
                    TargetPage = "/Account/Logout"
                };

                return RedirectToPage(pageName: "/Message", routeValues: messageModel);
            }

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Clients/Index", new { area = "Admins" });
            }

            ObjectId clientId = new ObjectId(Id);

            FilterDefinition<Client> filter = Builders<Client>.Filter.Eq(c => c.Id, clientId);

            Client = await clientsRepository.GetOneAsync(filter);

            if (Client == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorClientNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "Clients/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            if (From != null && To != null && From.Value >= To.Value)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorDateRange"],
                    TargetArea = "Admins",
                    TargetPage = "Clients/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            FilterDefinition<ClientPayment> paymentsFilter = Builders<ClientPayment>.Filter.Eq(cp => cp.ClientId, clientId);

            if (From != null)
            {
                DateTime fromUtc = From.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                paymentsFilter &= Builders<ClientPayment>.Filter.Gte(cp => cp.PaymentTime, fromUtc);
            }

            if (To != null)
            {
                DateTime toUtc = To.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                paymentsFilter &= Builders<ClientPayment>.Filter.Lte(cp => cp.PaymentTime, toUtc);
            }

            ProjectionDefinition<ClientPayment, TransactionViewModel> paymentsProjection =
                    new BsonDocumentProjectionDefinition<ClientPayment, TransactionViewModel>(
                        BsonDocument.Parse("{\"_id\" : 1, \"TransactionType\": { $literal: 1 }, \"OrderId\": 1, \"SerialNumber\" : 1, \"Amount\" : 1, \"TimeAdded\" : \"$PaymentTime\", \"Note\": 1, \"OriginalTransactionType\" : \"$PaymentType\", \"OriginalOtherTransactionType\" : \"$OtherPaymentType\" }")
                        );

            FilterDefinition<ClientDue> duesFilter = Builders<ClientDue>.Filter.Eq(cd => cd.ClientId, clientId);

            if (From != null)
            {
                duesFilter &= Builders<ClientDue>.Filter.Gte(cd => cd.TimeAdded, From.Value);
            }

            if (To != null)
            {
                duesFilter &= Builders<ClientDue>.Filter.Lte(cd => cd.TimeAdded, To.Value);
            }

            ProjectionDefinition<ClientDue, TransactionViewModel> duesProjection =
                    new BsonDocumentProjectionDefinition<ClientDue, TransactionViewModel>(
                        BsonDocument.Parse("{\"_id\" : 1, \"TransactionType\": { $literal: 0 }, \"OrderId\": 1, \"SerialNumber\" : 1, \"Amount\" : 1, \"TimeAdded\" : 1, \"Note\": 1, \"OriginalTransactionType\" : \"$DueType\", \"OriginalOtherTransactionType\" : \"$OtherDueType\" }")
            );

            TransactionsViewModel model = await transactionsRepository
                .GetTransactions(CurrentPage, PageSize, paymentsFilter, paymentsProjection, duesFilter, duesProjection);

            Summary = model.Summary;

            (long count, IReadOnlyList<TransactionViewModel> documents) results = model.Transactions;

            ViewModel = new PagingViewModel<TransactionViewModel>()
            {
                Items = results.documents,
                PagedItems = new StaticPagedList<TransactionViewModel>(results.documents, CurrentPage, PageSize, (int)results.count),
                Count = (int)results.count
            };

            return Page();
        }

        public async Task<IActionResult> OnPostAddPayment([FromServices] IServiceProvider serviceProvider,
            [FromServices] IStringLocalizer<SharedResource> localizer, [FromServices] IEncryptionService encryptionService,
            [FromServices] ITransactionsRepository transactionsRepository,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer,
            [FromServices] INotificationStorageService notificationStorage,
            [FromServices] INotificationService notificationService)
        {
            var validationContext = new ValidationContext(AddClientPaymentViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId clientId = new ObjectId(AddClientPaymentViewModel.ClientId);

            FilterDefinition<Client> filter = Builders<Client>.Filter.Eq(c => c.Id, clientId);

            ProjectionDefinition<Client, AccountNotificationInfo> projection = Builders<Client>.Projection.As<AccountNotificationInfo>();

            AccountNotificationInfo clientInfo = await clientsRepository.GetOneAsAsync(filter, projection);

            if (clientInfo == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorClientNotFound", localizer["errorClientNotFound"] }
                };

                return new JsonResult(response);
            }

            ObjectId? orderId = string.IsNullOrWhiteSpace(AddClientPaymentViewModel.OrderId)
                ? null : new ObjectId(AddClientPaymentViewModel.OrderId);

            string serialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant();

            ClientPayment payment = new ClientPayment()
            {
                ClientId = clientId,
                OrderId = orderId,
                SerialNumber = serialNumber,
                Amount = AddClientPaymentViewModel.Amount,
                PaymentTime = AddClientPaymentViewModel.PaymentTime.ToUniversalTime(),
                PaymentType = AddClientPaymentViewModel.PaymentType,
                OtherPaymentType = AddClientPaymentViewModel.OtherPaymentType,
                Note = AddClientPaymentViewModel.Note
            };

            DatabaseOperationResult operationResult = await transactionsRepository.AddClientPayment(payment);

            if (!operationResult.Result)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral", localizer["errorGeneral"] }
                };

                return new JsonResult(response);
            }

            response.Result = true;

            if (clientInfo?.EnableNotifications != true)
            {
                return new JsonResult(response);
            }

            Dictionary<string, string> dataPayload = new Dictionary<string, string>
            {
                { Notifications.Event, Notifications.AddedBalanceToWallet },
                { Notifications.Uid, clientInfo.Uid.ToString() }
            };

            AppNotification appNotification = new AppNotification()
            {
                ArabicTitle = localizer["appName"],
                EnglishTitle = localizer["appName"],
                ArabicMessage = string.Format(backgroundServicesLocalizer["addedToWalletMessageAr"], payment.Amount, backgroundServicesLocalizer["currencySymbolAr"]),
                EnglishMessage = string.Format(backgroundServicesLocalizer["addedToWalletMessageEn"], payment.Amount, backgroundServicesLocalizer["currencySymbolEn"]),
                Link = null,
                Data = dataPayload,
                IsRead = false,
                Time = DateTime.UtcNow
            };

            BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToClient(clientInfo.Id, appNotification));

            if (!string.IsNullOrWhiteSpace(clientInfo.Token))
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

            return new JsonResult(response);
        }

        public async Task<IActionResult> OnPostAddDue([FromServices] IServiceProvider serviceProvider,
            [FromServices] IStringLocalizer<SharedResource> localizer, [FromServices] IEncryptionService encryptionService,
            [FromServices] ITransactionsRepository transactionsRepository,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer,
            [FromServices] INotificationStorageService notificationStorage,
            [FromServices] INotificationService notificationService)
        {
            var validationContext = new ValidationContext(AddClientDueViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId clientId = new ObjectId(AddClientDueViewModel.ClientId);

            FilterDefinition<Client> filter = Builders<Client>.Filter.Eq(c => c.Id, clientId);

            ProjectionDefinition<Client, AccountNotificationInfo> projection = Builders<Client>.Projection.As<AccountNotificationInfo>();

            AccountNotificationInfo clientInfo = await clientsRepository.GetOneAsAsync(filter, projection);

            if (clientInfo == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorClientNotFound", localizer["errorClientNotFound"] }
                };

                return new JsonResult(response);
            }

            ObjectId? orderId = string.IsNullOrWhiteSpace(AddClientDueViewModel.OrderId)
                ? null : new ObjectId(AddClientDueViewModel.OrderId);

            string serialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant();

            ClientDue due = new ClientDue()
            {
                ClientId = clientId,
                OrderId = orderId,
                SerialNumber = serialNumber,
                Amount = AddClientDueViewModel.Amount,
                TimeAdded = AddClientDueViewModel.TimeAdded.ToUniversalTime(),
                DueType = AddClientDueViewModel.DueType,
                OtherDueType = AddClientDueViewModel.OtherDueType,
                Note = AddClientDueViewModel.Note
            };

            DatabaseOperationResult operationResult = await transactionsRepository.AddClientDue(due);

            if (!operationResult.Result)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral", localizer["errorGeneral"] }
                };

                return new JsonResult(response);
            }

            response.Result = true;

            if (clientInfo?.EnableNotifications != true)
            {
                return new JsonResult(response);
            }

            Dictionary<string, string> dataPayload = new Dictionary<string, string>
            {
                { Notifications.Event, Notifications.DeductedBalanceFromWallet },
                { Notifications.Uid, clientInfo.Uid.ToString() }
            };

            AppNotification appNotification = new AppNotification()
            {
                ArabicTitle = localizer["appName"],
                EnglishTitle = localizer["appName"],
                ArabicMessage = string.Format(backgroundServicesLocalizer["deductedFromWalletMessageAr"], due.Amount, backgroundServicesLocalizer["currencySymbolAr"]),
                EnglishMessage = string.Format(backgroundServicesLocalizer["deductedFromWalletMessageEn"], due.Amount, backgroundServicesLocalizer["currencySymbolEn"]),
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

            return new JsonResult(response);
        }

        public async Task<JsonResult> OnGetOrders([FromServices] IDatabaseRepository<Order> ordersRepository,
            string search, int page = 1, int pageSize = 50)
        {
            Expression<Func<Order, bool>> ordersFilter;

            if (string.IsNullOrWhiteSpace(search))
            {
                ordersFilter = s => true;
            }
            else
            {
                ordersFilter = order => order.SerialNumber.Contains(search) || order.Products.Contains(search)
                     || (order.Note != null && order.Note.Contains(search)) || order.PickUpLocation.Name.Contains(search);
            }

            Expression<Func<Order, OrderPaginationItem>> expression = o => new OrderPaginationItem()
            {
                Id = o.Id,
                Text = o.SerialNumber
            };

            ProjectionDefinition<Order, OrderPaginationItem> projection = Builders<Order>.Projection.Expression(expression);

            (long count, IReadOnlyList<OrderPaginationItem> documents) orders = await ordersRepository
                .GetManyAsync(page, pageSize, ordersFilter, projection);

            double pagesCount = orders.count / pageSize;

            bool more = page < Math.Ceiling(pagesCount);

            PaginationModel model = new PaginationModel()
            {
                Results = orders.documents,
                Pagination = new Dictionary<string, bool>
                {
                    { "more" , more }
                }
            };

            return new JsonResult(model);
        }
    }
}
