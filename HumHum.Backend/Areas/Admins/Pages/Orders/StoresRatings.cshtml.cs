using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Admins.Orders;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Shared.Orders;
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

namespace HumHum.Backend.Areas.Admins.Pages.Orders
{
    public class StoresRatingsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IOrdersRatingsRepository repository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "search")]
        public string Search { get; set; } = "";

        [FromQuery(Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; } = 10;

        [FromQuery(Name = "storeId")]
        public string StoreId { get; set; } = "";

        [BindProperty]
        public StoreOrderRatingViewModel ShowViewModel { get; set; }

        public PagingViewModel<StoreOrderRatingViewModel> ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public StoresRatingsModel(IDatabaseRepository<Admin> adminsRepository,
            IOrdersRatingsRepository repository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.repository = repository;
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

            bool? isAuthorized = Admin?.IsAuthorized(Admin.OrdersPermission);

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

            (long count, IReadOnlyList<StoreOrderRatingViewModel> documents) results = await repository
                            .GetStoresRatings(CurrentPage, PageSize, Search, StoreId);

            ViewModel = new PagingViewModel<StoreOrderRatingViewModel>()
            {
                Items = results.documents,
                PagedItems = new StaticPagedList<StoreOrderRatingViewModel>(results.documents, CurrentPage,
                PageSize, (int)results.count),
                Count = (int)results.count
            };

            return Page();
        }
    }
}
