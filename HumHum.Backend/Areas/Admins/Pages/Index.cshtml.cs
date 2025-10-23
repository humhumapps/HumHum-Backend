using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins;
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

namespace HumHum.Backend.Areas.Admins.Pages
{
    public class IndexModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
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

        public StatisticsViewModel ViewModel { get; set; }

        public IReadOnlyList<OrderSummaryViewModel> OrdersSummaries;

        public PagingViewModel<CaptainViewModel> CaptainsViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        private Random random;

        public IndexModel(IDatabaseRepository<Admin> adminsRepository,
            IRedisStorageRepository settingsRepository,
            IComplexQueriesRepository complexRepository,
            IDatabaseRepository<Captain> captainsRepository,
            IOptions<GeoConfiguration> geoConfiguration,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.settingsRepository = settingsRepository;
            this.complexRepository = complexRepository;
            this.captainsRepository = captainsRepository;
            this.GeoConfiguration = geoConfiguration.Value;

            var claims = httpContext.HttpContext.User;

            LoggedInAdmin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Const.Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Const.Parameters.PhotoUrl).Value,
            };

            random = new Random();
        }

        public async Task<IActionResult> OnGet()
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            ViewModel = await complexRepository.GetStatisticsAsync();

            /*            ViewModel = new StatisticsViewModel()
                        {
                            ClientsCount = 44320,
                            CaptainsCount = 7472,
                            StoresCount = 4714,
                            BranchesCount = 2250,
                            AllOrdersCount = 84250,
                            CompletedOrdersCount = 35500,
                            PendingOrdersCount = 38250,
                            CancelledOrdersCount = 10500,
                            TotalIncome = 248500,
                            LastWeekOrders = getRandomOrders(4500, DateTime.Now.AddDays(-8)),
                            LastMonthOrders = getRandomOrders(15500, DateTime.Now.AddMonths(-1)),
                            LastYearOrders = getRandomOrders(75480, DateTime.Now.AddYears(-1)),
                            Captains = getRandomCaptains(2450)
                        };*/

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

            Expression<Func<Captain, bool>> onlineFilter = c => c.Availability == true && c.Location != null && c.LastLocationUpdate >= lastLocationTime;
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

        private List<OrderStatistics> getRandomOrders(int count, DateTime minDateValue)
        {
            List<OrderStatistics> orders = new List<OrderStatistics>(count);

            int dateRange = (DateTime.Today - minDateValue).Days;

            for (int i = 0; i < count; i++)
            {
                var randomLocation = getLocationInLatLngRad(30000);

                orders.Insert(i, new OrderStatistics(random.Next(15, 71), new LatLng(randomLocation.latitude, randomLocation.longitude),
                    new LatLng(randomLocation.latitude, randomLocation.longitude), minDateValue.AddDays(random.Next(dateRange)), null, getRandomWeightedOrderStatus()));
            }

            return orders;
        }

        private OrderStatus getRandomWeightedOrderStatus()
        {
            int cancelledOrdersPercentage = 20;
            int pendingOrdersPercentage = 20;
            int completedOrdersPercentage = 60;

            int randomPercentage = random.Next(0, 100);

            if ((randomPercentage -= cancelledOrdersPercentage) < 0)
            {
                return OrderStatus.CanceledByClient;
            }
            else if ((randomPercentage -= pendingOrdersPercentage) < 0)
            {
                return OrderStatus.Confirmed;
            }
            else
            {
                return OrderStatus.CaptainDroppedOff;
            }
        }

        private List<CaptainInfoViewModel> getRandomCaptains(int count)
        {
            List<CaptainInfoViewModel> captains = new List<CaptainInfoViewModel>(count);

            for (int i = 0; i < count; i++)
            {
                var randomLocation = getLocationInLatLngRad(30000);

                captains.Insert(i, new CaptainInfoViewModel(ObjectId.GenerateNewId(), "captain", new LatLng(randomLocation.latitude, randomLocation.longitude)));
            }

            return captains;
        }

        private (double latitude, double longitude) getLocationInLatLngRad(double radiusInMeters)
        {
            double x0 = 46.6752957;
            double y0 = 24.7135517;

            // Convert radius from meters to degrees.
            double radiusInDegrees = radiusInMeters / 111320f;

            // Get a random distance and a random angle.
            double u = random.NextDouble();
            double v = random.NextDouble();
            double w = radiusInDegrees * Math.Sqrt(u);
            double t = 2 * Math.PI * v;
            // Get the x and y delta values.
            double x = w * Math.Cos(t);
            double y = w * Math.Sin(t);

            //Convert to radians
            double radians = y0 * Math.PI / 180d;

            // Compensate the x value.
            double new_x = x / Math.Cos(radians);

            double foundLatitude;
            double foundLongitude;

            foundLatitude = y0 + y;
            foundLongitude = x0 + new_x;

            return (foundLatitude, foundLongitude);
        }
    }
}
