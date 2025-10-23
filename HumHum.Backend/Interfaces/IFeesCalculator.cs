using HumHum.Backend.ApiModels.Clients.Orders;
using HumHum.Backend.DataModels;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IFeesCalculator
    {
        Order AddProductToCart(Order order, Product product, AddToCartModel model);

        Order UpdateCart(Order order, Product product, UpdateCartModel model);

        Order DeleteFromCart(Order order, Product product, DeleteFromCartModel model);

        Task<Order> GetOrderDeliveryPrice(Order order);

        Order UseCoupon(Order order, Coupon coupon);

        Order UseOffer(Order order, Offer offer);

        Order UseWalletCredit(Order order, decimal wallet);

        Order CalculateOrderFees(Order order);

        Task<(decimal vatValue, StoreDue storeDue)> CalculateStoreCommission(Order order, Store store);

        CompanyPayment CalculateCaptainsCompanyCommission(Order order, Company company);
    }
}
