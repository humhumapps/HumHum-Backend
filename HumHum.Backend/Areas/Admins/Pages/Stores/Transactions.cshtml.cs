using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Stores;
using HumHum.Backend.ViewModels.Shared;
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

namespace HumHum.Backend.Areas.Admins.Pages.Stores
{
    public class TransactionsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<Store> storesRepository;
        private readonly ITransactionsRepository transactionsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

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

        public Store Store { get; set; }

        [BindProperty(SupportsGet = true)]
        public AddStorePaymentViewModel AddStorePaymentViewModel { get; set; }

        [BindProperty(SupportsGet = true)]
        public AddStoreDueViewModel AddStoreDueViewModel { get; set; }

        public PagingViewModel<TransactionViewModel> ViewModel { get; set; }

        public TransactionsSummary Summary { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public TransactionsModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<Store> storesRepository,
            ITransactionsRepository transactionsRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.storesRepository = storesRepository;
            this.transactionsRepository = transactionsRepository;
            this.localizer = localizer;

            var claims = httpContext.HttpContext.User;

            LoggedInAdmin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Const.Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Const.Parameters.PhotoUrl).Value,
            };
        }

        public async Task<IActionResult> OnGet()
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.StoresTransactionsPermission);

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
                return RedirectToPage("/Stores/Index", new { area = "Admins" });
            }

            ObjectId storeId = new ObjectId(Id);

            FilterDefinition<Store> filter = Builders<Store>.Filter.Eq(s => s.Id, storeId);

            Store = await storesRepository.GetOneAsync(filter);

            if (Store == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorStoreNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "Stores/Index"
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
                    TargetPage = "Stores/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            FilterDefinition<StorePayment> paymentsFilter = Builders<StorePayment>.Filter.Eq(sp => sp.StoreId, storeId);

            if (From != null)
            {
                DateTime fromUtc = From.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                paymentsFilter &= Builders<StorePayment>.Filter.Gte(sp => sp.PaymentTime, fromUtc);
            }

            if (To != null)
            {
                DateTime toUtc = To.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                paymentsFilter &= Builders<StorePayment>.Filter.Lte(sp => sp.PaymentTime, toUtc);
            }

            ProjectionDefinition<StorePayment, TransactionViewModel> paymentsProjection =
                    new BsonDocumentProjectionDefinition<StorePayment, TransactionViewModel>(
                        BsonDocument.Parse("{\"_id\" : 1, \"TransactionType\": { $literal: 1 }, \"OrderId\": 1, \"SerialNumber\" : 1, \"Amount\" : 1, \"TimeAdded\" : \"$PaymentTime\", \"Note\": 1, \"OriginalTransactionType\" : \"$PaymentType\", \"OriginalOtherTransactionType\" : \"$OtherPaymentType\" }")
                        );

            FilterDefinition<StoreDue> duesFilter = Builders<StoreDue>.Filter.Eq(sd => sd.StoreId, storeId);

            if (From != null)
            {
                duesFilter &= Builders<StoreDue>.Filter.Gte(sd => sd.TimeAdded, From.Value);
            }

            if (To != null)
            {
                duesFilter &= Builders<StoreDue>.Filter.Lte(sd => sd.TimeAdded, To.Value);
            }

            ProjectionDefinition<StoreDue, TransactionViewModel> duesProjection =
                    new BsonDocumentProjectionDefinition<StoreDue, TransactionViewModel>(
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
            [FromServices] ITransactionsRepository transactionsRepository)
        {
            var validationContext = new ValidationContext(AddStorePaymentViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId storeId = new ObjectId(AddStorePaymentViewModel.StoreId);

            string serialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant();

            StorePayment payment = new StorePayment()
            {
                StoreId = storeId,
                SerialNumber = serialNumber,
                Amount = AddStorePaymentViewModel.Amount,
                PaymentTime = AddStorePaymentViewModel.PaymentTime.ToUniversalTime(),
                PaymentType = AddStorePaymentViewModel.PaymentType,
                OtherPaymentType = AddStorePaymentViewModel.OtherPaymentType,
                Note = AddStorePaymentViewModel.Note
            };

            DatabaseOperationResult operationResult = await transactionsRepository.AddStorePayment(payment);

            if (operationResult.Result)
            {
                response.Result = true;
            }
            else
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral", localizer["errorGeneral"] }
                };
            }

            return new JsonResult(response);
        }

        public async Task<IActionResult> OnPostAddDue([FromServices] IServiceProvider serviceProvider,
            [FromServices] IStringLocalizer<SharedResource> localizer, [FromServices] IEncryptionService encryptionService,
            [FromServices] ITransactionsRepository transactionsRepository)
        {
            var validationContext = new ValidationContext(AddStoreDueViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId storeId = new ObjectId(AddStoreDueViewModel.StoreId);

            string serialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant();

            StoreDue due = new StoreDue()
            {
                StoreId = storeId,
                SerialNumber = serialNumber,
                Amount = AddStoreDueViewModel.Amount,
                TimeAdded = AddStoreDueViewModel.TimeAdded.ToUniversalTime(),
                DueType = AddStoreDueViewModel.DueType,
                OtherDueType = AddStoreDueViewModel.OtherDueType,
                Note = AddStoreDueViewModel.Note
            };

            DatabaseOperationResult operationResult = await transactionsRepository.AddStoreDue(due);

            if (operationResult.Result)
            {
                response.Result = true;
            }
            else
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral", localizer["errorGeneral"] }
                };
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
