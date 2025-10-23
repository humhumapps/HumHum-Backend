using Hangfire;
using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class ClientRefundService : IClientRefundService
    {
        private readonly IDatabaseRepository<Order> ordersRepository;
        private readonly IDatabaseRepository<Client> clientsRepository;
        private readonly INotificationService notificationService;
        private readonly INotificationStorageService notificationStorage;
        private readonly UrwayPaymentService paymentService;
        private readonly IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer;
        private readonly ILogger<ClientRefundService> logger;

        public ClientRefundService(IDatabaseRepository<Order> ordersRepository,
            IDatabaseRepository<Client> clientsRepository,
            INotificationService notificationService,
            INotificationStorageService notificationStorage,
            UrwayPaymentService paymentService,
            IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer,
            ILogger<ClientRefundService> logger)
        {
            this.ordersRepository = ordersRepository;
            this.clientsRepository = clientsRepository;
            this.notificationService = notificationService;
            this.notificationStorage = notificationStorage;
            this.paymentService = paymentService;
            this.backgroundServicesLocalizer = backgroundServicesLocalizer;
            this.logger = logger;
        }

        public async Task<bool> RefundClientAsync(string orderId)
        {
            try
            {
                ObjectId orderObjectId = new ObjectId(orderId);

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderObjectId);

                ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                    .Include(o => o.ClientId)
                    .Include(o => o.SerialNumber)
                    .Include(o => o.NetAmount)
                    .Include(o => o.PaymentDetails)
                    .Include(o => o.ClientOrderPaymentStatus);

                Order order = await ordersRepository.GetOneAsync(orderFilter, orderProjection);

                if (order == null)
                {
                    cancelRefundJob(orderObjectId);

                    return false;
                }

                switch (order.ClientOrderPaymentStatus)
                {
                    case ClientOrderPaymentStatus.ElectronicPayment:
                        break;
                    case ClientOrderPaymentStatus.StartedRefunding:
                        return await checkRefundStatusAsync(order);
                    case ClientOrderPaymentStatus.RefundedSuccessfully:
                        cancelRefundJob(orderObjectId);
                        return true;
                    default:
                        cancelRefundJob(orderObjectId);
                        return false;
                }

                UrwayPaymentReponse gatewayResponse = order.PaymentDetails.PaymentGatewayResponse as UrwayPaymentReponse;

                string transactionId = !string.IsNullOrWhiteSpace(gatewayResponse.Udf2) ? gatewayResponse.Udf2 : gatewayResponse.TranId;

                UrwayPaymentReponse refundApiResponse = await paymentService.PerformPaymentApiAction(UrwayPaymentRequest.RefundAction, order.Id, order.NetAmount, urWayPaymentId: transactionId);

                if (refundApiResponse?.Result == null)
                {
                    cancelRefundJob(orderObjectId);

                    return false;
                }

                bool isSuccess = refundApiResponse.Result == "Successful";

                UpdateDefinition<Order> orderUpdate;

                if (isSuccess || refundApiResponse.ResponseCode == "633" || refundApiResponse.ResponseCode == "640" || refundApiResponse.ResponseCode == "644")
                {
                    orderUpdate = Builders<Order>.Update.Set(o => o.ClientOrderPaymentStatus, ClientOrderPaymentStatus.StartedRefunding);
                }
                else
                {
                    orderUpdate = Builders<Order>.Update.Set(o => o.ClientOrderPaymentStatus, ClientOrderPaymentStatus.RefundFailed);
                }

                DatabaseOperationResult operationResult = await ordersRepository.UpdateOneAsync(orderFilter, orderUpdate);
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.ClientRefundService, ex, "Failed to refund client with order id: {0}", orderId);
            }

            return false;
        }

        private async Task<bool> checkRefundStatusAsync(Order order)
        {
            UrwayPaymentReponse gatewayResponse = order.PaymentDetails.PaymentGatewayResponse as UrwayPaymentReponse;

            string transactionId = !string.IsNullOrWhiteSpace(gatewayResponse.Udf2) ? gatewayResponse.Udf2 : gatewayResponse.TranId;

            UrwayPaymentReponse refundApiResponse = await paymentService
                .PerformPaymentApiAction(UrwayPaymentRequest.TransactionInquiry, order.Id, order.NetAmount, urWayPaymentId: transactionId, udf2: UrwayPaymentRequest.RefundAction);

            if (refundApiResponse?.Result == null)
            {
                return false;
            }

            bool isSuccess = refundApiResponse.Result == "Successful";

            UpdateDefinition<Order> orderUpdate;

            if (isSuccess)
            {
                orderUpdate = Builders<Order>.Update.Set(o => o.ClientOrderPaymentStatus, ClientOrderPaymentStatus.RefundedSuccessfully);
            }
            else
            {
                orderUpdate = Builders<Order>.Update.Set(o => o.ClientOrderPaymentStatus, ClientOrderPaymentStatus.RefundFailed);
            }

            FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, order.Id);

            DatabaseOperationResult operationResult = await ordersRepository.UpdateOneAsync(orderFilter, orderUpdate);

            if (operationResult.Result && operationResult.IsModified)
            {
                Expression<Func<Client, bool>> clientFilter = c => c.Id == order.ClientId;

                ProjectionDefinition<Client, AccountNotificationInfo> clientProjeciton = Builders<Client>.Projection
                    .As<AccountNotificationInfo>();

                AccountNotificationInfo clientInfo = await clientsRepository.GetOneAsAsync(clientFilter, clientProjeciton);

                if (clientInfo?.EnableNotifications == true)
                {
                    Dictionary<string, string> dataPayload = new Dictionary<string, string>
                    {
                        { Notifications.Event, Notifications.OrderWasRefundedSuccessfully },
                        { Notifications.Data, order.Id.ToString() },
                        { Notifications.Uid, clientInfo?.Uid.ToString() }
                    };

                    AppNotification appNotification = new AppNotification()
                    {
                        ArabicTitle = backgroundServicesLocalizer["appName"],
                        EnglishTitle = backgroundServicesLocalizer["appName"],
                        ArabicMessage = string.Format(backgroundServicesLocalizer["orderRefundedSuccessfullyAr"], order.NetAmount, backgroundServicesLocalizer["currencySymbolAr"]),
                        EnglishMessage = string.Format(backgroundServicesLocalizer["orderRefundedSuccessfullyEn"], order.NetAmount, backgroundServicesLocalizer["currencySymbolEn"]),
                        Link = null,
                        Data = dataPayload,
                        IsRead = false,
                        Time = DateTime.UtcNow
                    };

                    BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToClient(clientInfo.Id, appNotification));

                    if (!string.IsNullOrWhiteSpace(clientInfo?.Token))
                    {
                        NotificationPayload notificationPayload;

                        if (clientInfo.Language == Application.EnglishLanguage)
                        {
                            notificationPayload = new NotificationPayload()
                            {
                                Title = appNotification.EnglishTitle,
                                Body = appNotification.EnglishMessage,
                                Sound = Notifications.SoundFileName,
                            };
                        }
                        else
                        {
                            notificationPayload = new NotificationPayload()
                            {
                                Title = appNotification.ArabicTitle,
                                Body = appNotification.ArabicMessage,
                                Sound = Notifications.SoundFileName,
                            };
                        }

                        BackgroundJob.Enqueue(() => notificationService.NotifyClientAsync(notificationPayload, dataPayload, clientInfo.Token, null));
                    }
                }

                cancelRefundJob(order.Id);
            }

            return isSuccess;
        }

        private bool cancelRefundJob(ObjectId orderId)
        {
            string jobId = $"refund_{orderId}";

            return RecurringJobUtils.DeleteRecurringJob(jobId, logger);
        }
    }
}
