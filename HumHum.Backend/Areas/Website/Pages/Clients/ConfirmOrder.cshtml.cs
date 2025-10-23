using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Website.Pages.Clients
{
    public class ConfirmOrderModel : PageModel
    {
        private readonly IDatabaseRepository<Order> repository;
        private readonly UrwayPaymentService paymentService;
        private readonly IOrdersTransactionalRepository ordersRepository;
        private readonly IOrdersGateaway ordersGateaway;
        private readonly IStringLocalizer<SharedResource> localizer;

        public ConfirmOrderModel(IDatabaseRepository<Order> repository,
            UrwayPaymentService paymentService,
            IOrdersTransactionalRepository ordersRepository,
            IOrdersGateaway ordersGateaway,
            IStringLocalizer<SharedResource> localizer)
        {
            this.repository = repository;
            this.paymentService = paymentService;
            this.ordersRepository = ordersRepository;
            this.ordersGateaway = ordersGateaway;
            this.localizer = localizer;
        }

        public async Task<IActionResult> OnGet(string orderId)
        {
            if (!ObjectId.TryParse(orderId, out ObjectId orderObjectId))
            {
                return RedirectToPage("/FinishedPayment", new { Result = false, Message = localizer["errorInvalidInput"] });
            }

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                           .Include(o => o.ClientId)
                           .Include(o => o.CaptainId)
                           .Include(o => o.ExternalBranchId)
                           .Include(o => o.NetAmount)
                           .Include(o => o.OrderStatus)
                           .Include(o => o.PaymentMethod)
                           .Include(o => o.PaymentDetails)
                           .Include(o => o.Coupon)
                           .Include(o => o.Offer)
                           .Include(o => o.OrdersReceivingPlatform);

            Order order = await repository.GetOneAsync(orderFilter, orderProjection);

            if (order == null)
            {
                return RedirectToPage("/FinishedPayment", new { Result = false, Message = localizer["errorOrderNotFound"] });
            }

            if (order.PaymentMethod != null && order.PaymentMethod != PaymentMethod.Cash)
            {
                return RedirectToPage("/FinishedPayment", new { Result = false, Message = localizer["errorAlreadyPaidForOrder"] });
            }

            UrwayPaymentReponse gatewayResponse = order.PaymentDetails.PaymentGatewayResponse as UrwayPaymentReponse;

            UrwayPaymentReponse paymentApiResponse = await paymentService.PerformPaymentApiAction(UrwayPaymentRequest.TransactionInquiry, order.Id, order.NetAmount, urWayPaymentId: gatewayResponse.PayId);

            if (paymentApiResponse?.Result == null)
            {
                return RedirectToPage("/FinishedPayment", new { Result = false, Message = localizer["errorPaymentGeneral"] });
            }

            bool isSuccess = paymentApiResponse.Result == "Successful";

            if (!isSuccess)
            {
                string errorMessage;

                if (paymentApiResponse?.ResponseCode == "551" || paymentApiResponse?.ResponseCode == "714")
                {
                    errorMessage = localizer["errorInsufficientFunds"];
                }
                else
                {
                    errorMessage = string.Format(localizer["errorPaymentGeneralWithCode"], paymentApiResponse?.ResponseCode);
                }

                return RedirectToPage("/FinishedPayment", new { Result = false, Message = errorMessage });
            }

            order.PaymentDetails.PaymentTime = DateTime.UtcNow;
            order.PaymentDetails.PaymentGateway = PaymentGateway.URWay;
            order.PaymentDetails.PaymentGatewayResponse = paymentApiResponse;
            order.PaymentDetails.PaymentMethod = PaymentUtils.GetPaymentMethod(paymentApiResponse.CardBrand);

            DatabaseOperationResult operationResult = await ordersRepository.ConfirmCartOrderPayment(order);

            bool result = operationResult.Result && operationResult.IsModified;

            if (result)
            {
                if (order.OrdersReceivingPlatform == BranchOrdersReceivingPlatform.HumHumPartnersApp)
                {
                    await ordersGateaway.DispatchOrderAsync(order.Id);
                }
                else
                {
                    ordersGateaway.SendOrderToGrubtech(order.Id, order.ExternalBranchId);
                }

                return RedirectToPage("/FinishedPayment", new { Result = true, Message = localizer["paymentCompletedMessage"] });
            }
            else
            {
                return RedirectToPage("/FinishedPayment", new { Result = false, Message = localizer["errorPaymentGeneral"] });
            }
        }
    }
}
