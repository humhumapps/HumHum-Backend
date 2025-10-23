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
using HumHum.Backend.ViewModels.Shared.Captains;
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

namespace HumHum.Backend.Areas.Admins.Pages.Captains
{
    public class TransactionsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<Captain> captainsRepository;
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

        public Captain Captain { get; set; }

        [BindProperty(SupportsGet = true)]
        public AddCaptainPaymentViewModel AddCaptainPaymentViewModel { get; set; }

        [BindProperty(SupportsGet = true)]
        public AddCaptainDueViewModel AddCaptainDueViewModel { get; set; }

        //public List<TransactionViewModel> ViewModel { get; set; }

        public PagingViewModel<TransactionViewModel> ViewModel { get; set; }

        public TransactionsSummary Summary { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public TransactionsModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<Captain> captainsRepository,
            ITransactionsRepository transactionsRepository,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.captainsRepository = captainsRepository;
            this.transactionsRepository = transactionsRepository;

            var claims = httpContext.HttpContext.User;

            LoggedInAdmin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Parameters.PhotoUrl).Value,
            };
        }

        public async Task<IActionResult> OnGet([FromServices] IStringLocalizer<SharedResource> localizer)
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.CaptainsTransactionsPermission);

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
                return RedirectToPage("/Captains/Index", new { area = "Admins" });
            }

            ObjectId captainId = new ObjectId(Id);

            FilterDefinition<Captain> filter = Builders<Captain>.Filter.Eq(c => c.Id, captainId);

            Captain = await captainsRepository.GetOneAsync(filter);

            if (Captain == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorCaptainNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "Captains/Index"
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
                    TargetPage = "Captains/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            FilterDefinition<CaptainPayment> paymentsFilter = Builders<CaptainPayment>.Filter.Eq(cp => cp.CaptainId, captainId);

            if (From != null)
            {
                DateTime fromUtc = From.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                paymentsFilter &= Builders<CaptainPayment>.Filter.Gte(cp => cp.PaymentTime, fromUtc);
            }

            if (To != null)
            {
                DateTime toUtc = To.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                paymentsFilter &= Builders<CaptainPayment>.Filter.Lte(cp => cp.PaymentTime, toUtc);
            }

            ProjectionDefinition<CaptainPayment, TransactionViewModel> paymentsProjection =
                    new BsonDocumentProjectionDefinition<CaptainPayment, TransactionViewModel>(
                        BsonDocument.Parse("{\"_id\" : 1, \"TransactionType\": { $literal: 1 }, \"OrderId\": 1, \"SerialNumber\" : 1, \"Amount\" : 1, \"TimeAdded\" : \"$PaymentTime\", \"Note\": 1, \"OriginalTransactionType\" : \"$PaymentType\", \"OriginalOtherTransactionType\" : \"$OtherPaymentType\" }")
                        );

            FilterDefinition<CaptainDue> duesFilter = Builders<CaptainDue>.Filter.Eq(cd => cd.CaptainId, captainId);

            if (From != null)
            {
                duesFilter &= Builders<CaptainDue>.Filter.Gte(cd => cd.TimeAdded, From.Value);
            }

            if (To != null)
            {
                duesFilter &= Builders<CaptainDue>.Filter.Lte(cd => cd.TimeAdded, To.Value);
            }

            ProjectionDefinition<CaptainDue, TransactionViewModel> duesProjection =
                    new BsonDocumentProjectionDefinition<CaptainDue, TransactionViewModel>(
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

            /*            List<CaptainPayment> payments = await paymentsRepository.GetManyAsync(paymentsFilter);

                        List<CaptainDue> dues = await duesRepository.GetManyAsync(duesFilter);

                        List<TransactionViewModel> transactions = new List<TransactionViewModel>();

                        transactions.AddRange(payments.Select(p => new TransactionViewModel()
                        {
                            Id = p.Id,
                            TransactionType = TransactionType.Payment,
                            OrderId = p.OrderId,
                            SerialNumber = p.SerialNumber,
                            Amount = p.Amount,
                            TimeAdded = p.PaymentTime.ToLocalTime(),
                            TypeDescription = localizer[CaptainPayment.GetPaymentTypeDescription((int)p.PaymentType, p.OtherPaymentType)],
                            Note = p.Note
                        }));

                        transactions.AddRange(dues.Select(d => new TransactionViewModel()
                        {
                            Id = d.Id,
                            TransactionType = TransactionType.Due,
                            OrderId = d.OrderId,
                            SerialNumber = d.SerialNumber,
                            Amount = d.Amount,
                            TimeAdded = d.TimeAdded.ToLocalTime(),
                            TypeDescription = localizer[CaptainDue.GetDueTypeDescription((int)d.DueType, d.OtherDueType)],
                            Note = d.Note
                        }));

                        ViewModel = transactions.OrderByDescending(t => t.TimeAdded).ToList();*/

            return Page();
        }

        public async Task<JsonResult> OnPostAddPayment([FromServices] IServiceProvider serviceProvider,
            [FromServices] IStringLocalizer<SharedResource> localizer, [FromServices] IEncryptionService encryptionService,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer,
            [FromServices] INotificationService notificationService,
            [FromServices] INotificationStorageService notificationStorage)
        {
            var validationContext = new ValidationContext(AddCaptainPaymentViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId captainId = new ObjectId(AddCaptainPaymentViewModel.CaptainId);

            FilterDefinition<Captain> filter = Builders<Captain>.Filter.Eq(c => c.Id, captainId);

            ProjectionDefinition<Captain, AccountNotificationInfo> projection = Builders<Captain>.Projection.As<AccountNotificationInfo>();

            AccountNotificationInfo captainInfo = await captainsRepository.GetOneAsAsync(filter, projection);

            if (captainInfo == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCaptainNotFound", localizer["errorCaptainNotFound"] }
                };

                return new JsonResult(response);
            }

            ObjectId? orderId = string.IsNullOrWhiteSpace(AddCaptainPaymentViewModel.OrderId)
                ? null : new ObjectId(AddCaptainPaymentViewModel.OrderId);

            string serialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant();

            CaptainPayment payment = new CaptainPayment()
            {
                CaptainId = captainId,
                OrderId = orderId,
                SerialNumber = serialNumber,
                Amount = AddCaptainPaymentViewModel.Amount,
                PaymentTime = AddCaptainPaymentViewModel.PaymentTime.ToUniversalTime(),
                PaymentType = AddCaptainPaymentViewModel.PaymentType,
                OtherPaymentType = AddCaptainPaymentViewModel.OtherPaymentType,
                Note = AddCaptainPaymentViewModel.Note
            };

            DatabaseOperationResult operationResult = await transactionsRepository.AddCaptainPayment(payment, changeFreezedAccount: true);

            if (!operationResult.Result)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral", localizer["errorGeneral"] }
                };

                return new JsonResult(response);
            }

            response.Result = true;

            if (!captainInfo.EnableNotifications)
            {
                return new JsonResult(response);
            }

            Dictionary<string, string> dataPayload = new Dictionary<string, string>
            {
                { Notifications.Event, Notifications.AddedBalanceToWallet },
                { Notifications.Uid, captainInfo.Uid.ToString() }
            };

            AppNotification appNotification = new AppNotification()
            {
                ArabicTitle = localizer["appName"],
                EnglishTitle = localizer["appName"],
                ArabicMessage = string.Format(backgroundServicesLocalizer["addedToWalletMessageAr"], payment.Amount,
                      backgroundServicesLocalizer["currencySymbolAr"]),
                EnglishMessage = string.Format(backgroundServicesLocalizer["addedToWalletMessageEn"], payment.Amount, backgroundServicesLocalizer["currencySymbolEn"]),
                Link = null,
                Data = dataPayload,
                IsRead = false,
                Time = DateTime.UtcNow
            };

            BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(captainInfo.Id, appNotification));

            if (string.IsNullOrWhiteSpace(captainInfo.Token))
            {
                return new JsonResult(response);
            }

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

            return new JsonResult(response);
        }

        public async Task<JsonResult> OnPostAddDue([FromServices] IServiceProvider serviceProvider,
            [FromServices] IStringLocalizer<SharedResource> localizer, [FromServices] IEncryptionService encryptionService,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer,
            [FromServices] INotificationStorageService notificationStorage,
            [FromServices] INotificationService notificationService)
        {
            var validationContext = new ValidationContext(AddCaptainDueViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId captainId = new ObjectId(AddCaptainDueViewModel.CaptainId);

            FilterDefinition<Captain> filter = Builders<Captain>.Filter.Eq(c => c.Id, captainId);

            ProjectionDefinition<Captain, AccountNotificationInfo> projection = Builders<Captain>.Projection.As<AccountNotificationInfo>();

            AccountNotificationInfo captainInfo = await captainsRepository.GetOneAsAsync(filter, projection);

            if (captainInfo == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCaptainNotFound", localizer["errorCaptainNotFound"] }
                };

                return new JsonResult(response);
            }

            ObjectId? orderId = string.IsNullOrWhiteSpace(AddCaptainDueViewModel.OrderId)
                ? null : new ObjectId(AddCaptainDueViewModel.OrderId);

            string serialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant();

            CaptainDue due = new CaptainDue()
            {
                CaptainId = captainId,
                OrderId = orderId,
                SerialNumber = serialNumber,
                Amount = AddCaptainDueViewModel.Amount,
                TimeAdded = AddCaptainDueViewModel.TimeAdded.ToUniversalTime(),
                DueType = AddCaptainDueViewModel.DueType,
                OtherDueType = AddCaptainDueViewModel.OtherDueType,
                Note = AddCaptainDueViewModel.Note
            };

            DatabaseOperationResult operationResult = await transactionsRepository.AddCaptainDue(due);

            if (!operationResult.Result)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral", localizer["errorGeneral"] }
                };

                return new JsonResult(response);
            }

            response.Result = true;

            if (!captainInfo.EnableNotifications)
            {
                return new JsonResult(response);
            }

            Dictionary<string, string> dataPayload = new Dictionary<string, string>
            {
                { Notifications.Event, Notifications.DeductedBalanceFromWallet },
                { Notifications.Uid, captainInfo.Uid.ToString() }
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

            BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(captainInfo.Id, appNotification));

            if (string.IsNullOrWhiteSpace(captainInfo.Token))
            {
                return new JsonResult(response);
            }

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
