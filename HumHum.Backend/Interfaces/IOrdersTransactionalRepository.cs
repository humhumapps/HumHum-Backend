using HumHum.Backend.ApiModels.Captains.Orders;
using HumHum.Backend.ApiModels.Clients.Orders;
using HumHum.Backend.DataModels;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins.Orders;
using MongoDB.Bson;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IOrdersTransactionalRepository
    {
        Task<DatabaseOperationResult> ConfirmOrder(Order order, ConfirmOrderModel model);

        Task<DatabaseOperationResult> ConfirmCartOrder(Order order, PaymentMethod? paymentMethod, string note);

        Task<DatabaseOperationResult> ConfirmCartOrderPayment(Order order);

        Task<DatabaseOperationResult> UpdateCaptainLocation(ObjectId captainId, List<ObjectId> ordersIds, UpdateLocationModel model);

        Task<DatabaseOperationResult> CaptainAcceptOrder(Order order, Captain captain, List<OrderChatMessage> messages);

        Task<DatabaseOperationResult> ChangeCaptain(Order order, Captain captain);

        Task<DatabaseOperationResult> CaptainPickedUpOrder(Order order, OrderInvoice orderInvoice, List<OrderChatMessage> messages);

        Task<DatabaseOperationResult> CaptainFinishOrder(Order order, CaptainRateModel model, CaptainDue captainDue,
            CaptainPayment captainPayment, ClientDue clientDue, ClientPayment clientPayment, StoreDue storeDue, CompanyPayment companyPayment);

        Task<DatabaseOperationResult> CancelOrder(Order order, CancelOrderViewModel model, OrderCancellation orderCancellation);

        Task<DatabaseOperationResult> NoCaptainFound(Order order);

        Task<DatabaseOperationResult> ClientFinishOrder(Order order, ClientRateModel model);

        Task<DatabaseOperationResult> UpdateCaptainPayoutStatus(ObjectId orderId, ObjectId captainPaymentId, CaptainOrderDuesStatus status, PaymentDetails paymentDetails);

        Task<DatabaseOperationResult> SentCaptainPayout(ObjectId orderId, ObjectId captainPaymentId, PaymentDetails paymentDetails);

        Task<DatabaseOperationResult> CaptainPayoutSucceeded(ObjectId orderId, ObjectId captainPaymentId, PaymentDetails paymentDetails, CaptainDue captainDue);
    }
}
