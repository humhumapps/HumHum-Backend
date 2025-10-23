using HumHum.Backend.ViewModels.Admins.Orders;
using HumHum.Backend.ViewModels.Shared.Orders;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IOrdersRatingsRepository
    {
        Task<(long count, IReadOnlyList<OrderRatingViewModel> orders)> GetCaptainsRatings(int page, int pageSize, string search, string captainId);

        Task<(long count, IReadOnlyList<OrderRatingViewModel> orders)> GetClientsRatings(int page, int pageSize, string search, string clientId);

        Task<(long count, IReadOnlyList<StoreOrderRatingViewModel> orders)> GetStoresRatings(int page, int pageSize, string search, string storeId);
    }
}
