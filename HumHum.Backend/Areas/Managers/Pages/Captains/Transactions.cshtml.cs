using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Managers;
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
using System.Security.Claims;
using System.Threading.Tasks;
using X.PagedList;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Managers.Pages.Captains
{
    public class TransactionsModel : PageModel
    {
        private readonly IDatabaseRepository<Company> companiesRepository;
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

        public PagingViewModel<TransactionViewModel> ViewModel { get; set; }

        public TransactionsSummary Summary { get; set; }

        public CompanyManager LoggedInManager { get; set; }

        public CompanyManager Manager { get; set; }

        public TransactionsModel(IDatabaseRepository<Company> companiesRepository,
            IDatabaseRepository<Captain> captainsRepository,
            ITransactionsRepository transactionsRepository,
            IHttpContextAccessor httpContext)
        {
            this.companiesRepository = companiesRepository;
            this.captainsRepository = captainsRepository;
            this.transactionsRepository = transactionsRepository;

            var claims = httpContext.HttpContext.User;

            LoggedInManager = new CompanyManager()
            {
                Id = new ObjectId(claims.FindFirst(Const.Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                ManagerEmail = claims.FindFirst(ClaimTypes.Email).Value
            };
        }

        public async Task<IActionResult> OnGet([FromServices] IStringLocalizer<SharedResource> localizer)
        {
            FilterDefinition<Company> companyFilter = Builders<Company>.Filter.Eq(a => a.Id, LoggedInManager.Id);

            ProjectionDefinition<Company, CompanyManager> projection = Builders<Company>.Projection.As<CompanyManager>();

            Manager = await companiesRepository.GetOneAsAsync(companyFilter, projection);

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Captains/Index", new { area = "Managers" });
            }

            ObjectId captainId = new ObjectId(Id);

            FilterDefinition<Captain> filter = Builders<Captain>.Filter.Where(c => c.Id == captainId && c.CompanyId == LoggedInManager.Id);

            Captain = await captainsRepository.GetOneAsync(filter);

            if (Captain == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorCaptainNotFound"],
                    TargetArea = "Managers",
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
                    TargetArea = "Managers",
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

            return Page();
        }
    }
}
