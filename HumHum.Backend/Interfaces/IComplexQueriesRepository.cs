using HumHum.Backend.ApiModels.Captains.Orders;
using HumHum.Backend.DataModels;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Admins.Clients;
using HumHum.Backend.ViewModels.Managers;
using HumHum.Backend.ViewModels.Managers.Orders;
using HumHum.Backend.ViewModels.Shared.Captains;
using HumHum.Backend.ViewModels.Shared.Orders;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.GeoJsonObjectModel;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IComplexQueriesRepository
    {
        Task<StatisticsViewModel> GetStatisticsAsync();

        Task<ManagerStatisticsViewModel> GetManagerStatisticsAsync(ObjectId companyId);

        Task<TransactionsStatisticsViewModel> GetTransactionsStatisticsAsync();

        Task<CaptainViewModel> GetCaptainAsync(FilterDefinition<Captain> filter);

        Task<ClientViewModel> GetClientAsync(FilterDefinition<Client> filter);

        Task<(long count, IReadOnlyList<CaptainViewModel> captains)> GetCaptainsAsync(int page, int pageSize,
            FilterDefinition<Captain> filter);

        Task<List<GeoJsonPoint<GeoJson2DGeographicCoordinates>>> GetHeatmapAsync(GeoJsonPoint<GeoJson2DGeographicCoordinates> captainLocation);

        Task<(long count, IReadOnlyList<CaptainNewOrderSummary> orders)> GetCaptainNewOrdersAsync(int page, int pageSize,
            FilterDefinition<Order> filter);

        Task<(long count, IReadOnlyList<OrderSummaryViewModel> orders)> GetOrdersSummaries(int page, int pageSize,
            string search, List<FilterDefinition<Order>> orderFilters);

        Task<OrderDetailsViewModel> GetOrderDetailsViewModel(FilterDefinition<Order> orderFilter);

        Task<ManagerOrderDetailsViewModel> GetManagerOrderDetailsViewModel(FilterDefinition<Order> orderFilter);

        Task<IReadOnlyList<CaptainNotification>> GetCaptainNotifications(ObjectId captainId);

        Task<IReadOnlyList<ClientNotification>> GetClientNotifications(ObjectId clientId);
    }
}
