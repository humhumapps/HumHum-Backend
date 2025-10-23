using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Companies;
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
using System.Security.Claims;
using System.Threading.Tasks;
using X.PagedList;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Admins.Pages.Companies
{
    public class TransactionsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<Company> companiesRepository;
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

        public Company Company { get; set; }

        [BindProperty(SupportsGet = true)]
        public AddCompanyPaymentViewModel AddCompanyPaymentViewModel { get; set; }

        [BindProperty(SupportsGet = true)]
        public AddCompanyDueViewModel AddCompanyDueViewModel { get; set; }

        public PagingViewModel<TransactionViewModel> ViewModel { get; set; }

        public TransactionsSummary Summary { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public TransactionsModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<Company> companiesRepository,
            ITransactionsRepository transactionsRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.companiesRepository = companiesRepository;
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

        public async Task<IActionResult> OnGet([FromServices] IDatabaseRepository<CompanyPayment> paymentsRepository,
            [FromServices] IDatabaseRepository<CompanyDue> duesRepository)
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.CompaniesTransactionsPermission);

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
                return RedirectToPage("/Companies/Index", new { area = "Admins" });
            }

            ObjectId companyId = new ObjectId(Id);

            FilterDefinition<Company> filter = Builders<Company>.Filter.Eq(s => s.Id, companyId);

            Company = await companiesRepository.GetOneAsync(filter);

            if (Company == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorCompanyNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "Companies/Index"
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
                    TargetPage = "Companies/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            FilterDefinition<CompanyPayment> paymentsFilter = Builders<CompanyPayment>.Filter.Eq(cp => cp.CompanyId, companyId);

            if (From != null)
            {
                DateTime fromUtc = From.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                paymentsFilter &= Builders<CompanyPayment>.Filter.Gte(cp => cp.PaymentTime, fromUtc);
            }

            if (To != null)
            {
                DateTime toUtc = To.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                paymentsFilter &= Builders<CompanyPayment>.Filter.Lte(cp => cp.PaymentTime, toUtc);
            }

            ProjectionDefinition<CompanyPayment, TransactionViewModel> paymentsProjection =
                    new BsonDocumentProjectionDefinition<CompanyPayment, TransactionViewModel>(
                        BsonDocument.Parse("{\"_id\" : 1, \"TransactionType\": { $literal: 1 }, \"OrderId\": 1, \"SerialNumber\" : 1, \"Amount\" : 1, \"TimeAdded\" : \"$PaymentTime\", \"Note\": 1, \"OriginalTransactionType\" : \"$PaymentType\", \"OriginalOtherTransactionType\" : \"$OtherPaymentType\" }")
                        );

            FilterDefinition<CompanyDue> duesFilter = Builders<CompanyDue>.Filter.Eq(cd => cd.CompanyId, companyId);

            if (From != null)
            {
                duesFilter &= Builders<CompanyDue>.Filter.Gte(cd => cd.TimeAdded, From.Value);
            }

            if (To != null)
            {
                duesFilter &= Builders<CompanyDue>.Filter.Lte(cd => cd.TimeAdded, To.Value);
            }

            ProjectionDefinition<CompanyDue, TransactionViewModel> duesProjection =
                    new BsonDocumentProjectionDefinition<CompanyDue, TransactionViewModel>(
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
            var validationContext = new ValidationContext(AddCompanyPaymentViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId companyId = new ObjectId(AddCompanyPaymentViewModel.CompanyId);

            string serialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant();

            CompanyPayment payment = new CompanyPayment()
            {
                CompanyId = companyId,
                SerialNumber = serialNumber,
                Amount = AddCompanyPaymentViewModel.Amount,
                PaymentTime = AddCompanyPaymentViewModel.PaymentTime.ToUniversalTime(),
                PaymentType = AddCompanyPaymentViewModel.PaymentType,
                OtherPaymentType = AddCompanyPaymentViewModel.OtherPaymentType,
                Note = AddCompanyPaymentViewModel.Note
            };

            DatabaseOperationResult operationResult = await transactionsRepository.AddCompanyPayment(payment);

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
            var validationContext = new ValidationContext(AddCompanyDueViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId companyId = new ObjectId(AddCompanyDueViewModel.CompanyId);

            string serialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant();

            CompanyDue due = new CompanyDue()
            {
                CompanyId = companyId,
                SerialNumber = serialNumber,
                Amount = AddCompanyDueViewModel.Amount,
                TimeAdded = AddCompanyDueViewModel.TimeAdded.ToUniversalTime(),
                DueType = AddCompanyDueViewModel.DueType,
                OtherDueType = AddCompanyDueViewModel.OtherDueType,
                Note = AddCompanyDueViewModel.Note
            };

            DatabaseOperationResult operationResult = await transactionsRepository.AddCompanyDue(due);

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
    }
}
