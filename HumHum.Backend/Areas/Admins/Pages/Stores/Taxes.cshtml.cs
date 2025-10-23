using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Stores;
using HumHum.Backend.ViewModels.Shared;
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
using System.Linq;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;
using X.PagedList;

namespace HumHum.Backend.Areas.Admins.Pages.Stores
{
    public class TaxesModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly ITransactionsRepository transactionsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; } = 10;

        [FromQuery(Name = "storeId")]
        public string StoreId { get; set; }

        [FromQuery(Name = "from")]
        public DateTime? From { get; set; }

        [FromQuery(Name = "to")]
        public DateTime? To { get; set; }

        [BindProperty(SupportsGet = true)]
        public AddTaxIncomeViewModel AddTaxIncomeViewModel { get; set; }

        public PagingViewModel<TaxTransactionViewModel> ViewModel { get; set; }

        public TaxesTransactionsSummary Summary { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public TaxesModel(IDatabaseRepository<Admin> adminsRepository,
            ITransactionsRepository transactionsRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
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

            bool? isAuthorized = Admin?.IsAuthorized(Admin.StoresTaxesPermission);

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

            TaxesTransactionsViewModel model = await transactionsRepository
                .GetTaxes(CurrentPage, PageSize, StoreId, From, To);

            Summary = model.Summary;

            (long count, IReadOnlyList<TaxTransactionViewModel> documents) results = model.Taxes;

            ViewModel = new PagingViewModel<TaxTransactionViewModel>()
            {
                Items = results.documents,
                PagedItems = new StaticPagedList<TaxTransactionViewModel>(results.documents, CurrentPage, PageSize, (int)results.count),
                Count = (int)results.count
            };

            return Page();
        }

        public async Task<JsonResult> OnPostAddTaxIncome([FromServices] IServiceProvider serviceProvider,
            [FromServices] IEncryptionService encryptionService,
            [FromServices] IDatabaseRepository<TaxIncome> taxesIncomesRepository)
        {
            var validationContext = new ValidationContext(AddTaxIncomeViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            string serialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant();

            TaxIncome taxIncome = new TaxIncome()
            {
                SerialNumber = serialNumber,
                Amount = AddTaxIncomeViewModel.Amount,
                PaymentTime = AddTaxIncomeViewModel.PaymentTime.ToUniversalTime(),
                Note = AddTaxIncomeViewModel.Note
            };

            DatabaseOperationResult operationResult = await taxesIncomesRepository.InsertOneAsync(taxIncome);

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

        public async Task<JsonResult> OnGetStores([FromServices] IDatabaseRepository<Store> storesRepository,
            [FromQuery] string search, [FromQuery] int page, [FromQuery] int pageSize, [FromQuery] string lang = Const.Application.ArabicLanguage)
        {
            Expression<Func<Store, bool>> storesFilter;

            if (string.IsNullOrWhiteSpace(search))
            {
                storesFilter = s => true;
            }
            else
            {
                storesFilter = s => s.ArabicName.Contains(search) || s.EnglishName.Contains(search);
            }

            ProjectionDefinition<Store, Store> projection = Builders<Store>.Projection
                .Include(s => s.ArabicName)
                .Include(s => s.EnglishName);

            (long count, IReadOnlyList<Store> documents) stores = await storesRepository
                .GetManyAsync(page, pageSize, storesFilter, projection);

            double pagesCount = stores.count / pageSize;

            bool more = page < Math.Ceiling(pagesCount);

            Func<Store, PaginationItem> expression;

            if (lang == Const.Application.ArabicLanguage)
            {
                expression = s => new PaginationItem()
                {
                    Id = s.Id,
                    Text = s.ArabicName
                };
            }
            else
            {
                expression = s => new PaginationItem()
                {
                    Id = s.Id,
                    Text = s.EnglishName
                };
            }

            PaginationModel model = new PaginationModel()
            {
                Results = stores.documents.Select(expression),
                Pagination = new Dictionary<string, bool>
                {
                    { "more" , more }
                }
            };

            return new JsonResult(model);
        }

        public async Task<JsonResult> OnGetSelectedStores([FromServices] IDatabaseRepository<Store> storesRepository,
            [FromQuery] string selectedStores, string lang = Const.Application.ArabicLanguage)
        {
            List<ObjectId> selectedStoresIds = await JsonConvertUtils.DeserializeAsync<List<ObjectId>>(selectedStores)
                ?? new List<ObjectId>();

            FilterDefinition<Store> storesFilter = Builders<Store>.Filter.In(s => s.Id, selectedStoresIds);

            Expression<Func<Store, PaginationItem>> expression;

            if (lang == Const.Application.ArabicLanguage)
            {
                expression = s => new PaginationItem()
                {
                    Id = s.Id,
                    Text = s.ArabicName
                };
            }
            else
            {
                expression = s => new PaginationItem()
                {
                    Id = s.Id,
                    Text = s.EnglishName
                };
            }

            ProjectionDefinition<Store, PaginationItem> projection = Builders<Store>.Projection.Expression(expression);

            List<PaginationItem> stores = await storesRepository.GetManyAsAsync(storesFilter, projection);

            return new JsonResult(stores);
        }
    }
}
