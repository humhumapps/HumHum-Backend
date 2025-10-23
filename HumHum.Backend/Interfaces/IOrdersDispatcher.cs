using Hangfire;
using HumHum.Backend.DataModels;
using MongoDB.Bson;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IOrdersDispatcher
    {
        [AutomaticRetry(Attempts = 0)]
        Task DispatchOrderAsync(ObjectId orderId);

        [AutomaticRetry(Attempts = 0)]
        Task CancelOrderDispatchingAsync(ObjectId orderId);

        [AutomaticRetry(Attempts = 0)]
        Task CheckGrubtechOrderStatusAsync(ObjectId orderId);

        Task<bool> CancelGrubtechOrder(Order order, OrderCancellation orderCancellation, BranchOrderStatus branchOrderStatus);
    }
}
