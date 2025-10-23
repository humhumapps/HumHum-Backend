using MongoDB.Bson;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IOrdersGateaway
    {
        Task DispatchOrderAsync(ObjectId orderId);

        void SendOrderToGrubtech(ObjectId orderId, string grubtechBranchId);
    }
}
