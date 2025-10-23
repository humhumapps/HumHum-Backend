using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Shared.Orders;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using X.PagedList;
using HumHum.Backend.ViewModels.Managers;

namespace HumHum.Backend.Areas.Managers.Pages.Orders
{
    public class CaptainsRatingsModel : PageModel
    {
        private readonly IDatabaseRepository<Company> companiesRepository;
        private readonly IDatabaseRepository<Captain> captainsRepository;
        private readonly IOrdersRatingsRepository repository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "search")]
        public string Search { get; set; } = "";

        [FromQuery(Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; } = 10;

        [FromQuery(Name = "captainId")]
        public string CaptainId { get; set; } = "";

        [BindProperty]
        public OrderRatingViewModel ShowViewModel { get; set; }

        public PagingViewModel<OrderRatingViewModel> ViewModel { get; set; }

        public CompanyManager LoggedInManager { get; set; }

        public CompanyManager Manager { get; set; }

        public CaptainsRatingsModel(IDatabaseRepository<Company> companiesRepository,
            IDatabaseRepository<Captain> captainsRepository,
            IOrdersRatingsRepository repository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.companiesRepository = companiesRepository;
            this.captainsRepository = captainsRepository;
            this.repository = repository;
            this.localizer = localizer;

            var claims = httpContext.HttpContext.User;

            LoggedInManager = new CompanyManager()
            {
                Id = new ObjectId(claims.FindFirst(Const.Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                ManagerEmail = claims.FindFirst(ClaimTypes.Email).Value
            };
        }

        public async Task<IActionResult> OnGet()
        {
            FilterDefinition<Company> companyFilter = Builders<Company>.Filter.Eq(a => a.Id, LoggedInManager.Id);

            ProjectionDefinition<Company, CompanyManager> projection = Builders<Company>.Projection.As<CompanyManager>();

            Manager = await companiesRepository.GetOneAsAsync(companyFilter, projection);

            if (!ObjectId.TryParse(CaptainId, out ObjectId captainObjectId))
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorCaptainNotFound"],
                    TargetArea = "Managers",
                    TargetPage = "Orders/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            FilterDefinition<Captain> captainFilter = Builders<Captain>.Filter.Where(c => c.Id == captainObjectId && c.CompanyId == LoggedInManager.Id);

            bool doesExist = await captainsRepository.CountAsync(captainFilter) > 0;

            if (!doesExist)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorCaptainNotFound"],
                    TargetArea = "Managers",
                    TargetPage = "Orders/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            (long count, IReadOnlyList<OrderRatingViewModel> documents) results = await repository
                            .GetCaptainsRatings(CurrentPage, PageSize, Search, CaptainId);

            ViewModel = new PagingViewModel<OrderRatingViewModel>()
            {
                Items = results.documents,
                PagedItems = new StaticPagedList<OrderRatingViewModel>(results.documents, CurrentPage,
                PageSize, (int)results.count),
                Count = (int)results.count
            };

            return Page();
        }
    }
}
