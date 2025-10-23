using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Managers;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Shared.Captains;
using HumHum.Backend.ViewModels.Shared.Orders;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;
using X.PagedList;

namespace HumHum.Backend.Areas.Managers.Pages
{
    public class IndexModel : PageModel
    {
        private readonly IDatabaseRepository<Company> companiesRepository;
        private readonly IRedisStorageRepository settingsRepository;
        private readonly IComplexQueriesRepository complexRepository;
        private readonly IDatabaseRepository<Captain> captainsRepository;

        public GeoConfiguration GeoConfiguration { get; set; }

        [FromQuery(Name = "search")]
        public string Search { get; set; } = "";

        [FromQuery(Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; } = 10;

        [FromQuery(Name = "ordersStatus")]
        public string OrdersStatus { get; set; } = "";

        public ManagerStatisticsViewModel ViewModel { get; set; }

        public IReadOnlyList<OrderSummaryViewModel> OrdersSummaries;

        public PagingViewModel<CaptainViewModel> CaptainsViewModel { get; set; }

        public CompanyManager LoggedInManager { get; set; }

        public CompanyManager Manager { get; set; }

        public IndexModel(IDatabaseRepository<Company> companiesRepository,
            IRedisStorageRepository settingsRepository,
            IComplexQueriesRepository complexRepository,
            IDatabaseRepository<Captain> captainsRepository,
            IOptions<GeoConfiguration> geoConfiguration,
            IHttpContextAccessor httpContext)
        {
            this.companiesRepository = companiesRepository;
            this.settingsRepository = settingsRepository;
            this.complexRepository = complexRepository;
            this.captainsRepository = captainsRepository;
            this.GeoConfiguration = geoConfiguration.Value;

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

            ViewModel = await complexRepository.GetManagerStatisticsAsync(LoggedInManager.Id);

            FilterDefinition<Order> companyOrdersFilter = Builders<Order>.Filter.Eq(o => o.CaptainsCompanyId, LoggedInManager.Id);

            FilterDefinition<Order> orderStatusFilter;

            switch (OrdersStatus)
            {
                case "notAcceptedOrders":
                    orderStatusFilter = new ExpressionFilterDefinition<Order>(o => o.OrderStatus == OrderStatus.Confirmed || o.OrderStatus == OrderStatus.NoCaptainsFound);
                    break;
                case "pendingOrders":
                    orderStatusFilter = new ExpressionFilterDefinition<Order>(o => o.OrderStatus == OrderStatus.AcceptedByCaptain || o.OrderStatus == OrderStatus.CaptainPickedUp);
                    break;
                case "completedOrders":
                    orderStatusFilter = new ExpressionFilterDefinition<Order>(o => o.OrderStatus == OrderStatus.CaptainDroppedOff);
                    break;
                case "cancelledOrders":
                    orderStatusFilter = new ExpressionFilterDefinition<Order>(o => o.OrderStatus == OrderStatus.CanceledByClient || o.OrderStatus == OrderStatus.CanceledByCaptain);
                    break;
                default:
                    orderStatusFilter = new ExpressionFilterDefinition<Order>(o => o.OrderStatus != OrderStatus.UnConfirmed);
                    break;
            }

            List<FilterDefinition<Order>> filters = new List<FilterDefinition<Order>>()
            {
                companyOrdersFilter,
                orderStatusFilter
            };

            (long count, IReadOnlyList<OrderSummaryViewModel> orders) lastOrders = await complexRepository.GetOrdersSummaries(1, 10, null, filters);

            OrdersSummaries = lastOrders.orders;

            FilterDefinition<Captain> captainsFilter;

            if (string.IsNullOrWhiteSpace(Search))
            {
                captainsFilter = Builders<Captain>.Filter.Empty;
            }
            else
            {
                captainsFilter = Builders<Captain>.Filter.Where(c => c.Name.Contains(Search) || c.MobileNumber.Contains(Search) || c.Email.Contains(Search) || c.IdNumber.Contains(Search) || c.VehicleNumber.Contains(Search) || c.LicensePlateLetters.Contains(Search) || c.LicensePlateNumbers.Contains(Search));
            }

            int captainLastLocationUpdateLimit = (int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.CaptainLastLocationUpdateLimit), 30);

            DateTime lastLocationTime = DateTime.UtcNow - TimeSpan.FromMinutes(captainLastLocationUpdateLimit);

            Expression<Func<Captain, bool>> onlineFilter = c => c.CompanyId == LoggedInManager.Id && c.Availability == true && c.Location != null && c.LastLocationUpdate >= lastLocationTime;
            captainsFilter = onlineFilter & captainsFilter;

            var employeeStage = new LookupStageDefinition<Captain>()
            {
                InnerCollectionName = DatabaseDocumentUtils.GetCollectionName<Employee>(),
                OuterKey = new ExpressionFieldDefinition<Captain, ObjectId?>(c => c.EmployeeId).RenderField(),
                InnerKey = new ExpressionFieldDefinition<Employee, ObjectId>(e => e.Id).RenderField(),
                ResultField = new ExpressionFieldDefinition<CaptainViewModel, EmployeeViewModel>(c => c.Employee).RenderField(),
            };

            (long count, IReadOnlyList<CaptainViewModel> documents) results = await captainsRepository
                .GetJoinedAsync<CaptainViewModel>(CurrentPage, PageSize, employeeStage, null, captainsFilter, null);

            List<CaptainViewModel> captains = results.documents.ToList();

            CaptainsViewModel = new PagingViewModel<CaptainViewModel>()
            {
                Items = results.documents,
                PagedItems = new StaticPagedList<CaptainViewModel>(captains, CurrentPage,
                PageSize, (int)results.count),
                Count = (int)results.count
            };

            return Page();
        }
    }
}
