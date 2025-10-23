using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IClientRefundService
    {
        Task<bool> RefundClientAsync(string orderId);
    }
}
