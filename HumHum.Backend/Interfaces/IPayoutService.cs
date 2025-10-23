using HumHum.Backend.DataModels;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IPayoutService
    {
        Task<bool> SendCaptainPaymentAsync(Captain captain, CaptainPayment captainPayment, decimal paymentAmount);

        Task<bool> CheckPaymentStatusAsync(string orderId, string captainId, string captainPaymentId, string paymentReference, decimal amount);
    }
}
