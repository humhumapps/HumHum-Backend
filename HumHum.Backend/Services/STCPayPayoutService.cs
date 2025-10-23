using Hangfire;
using HumHum.Backend.ApiModels.Shared.Payments;
using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class STCPayPayoutService : IPayoutService, IDisposable
    {
        private readonly HttpClient client;
        private readonly IDatabaseRepository<CaptainPayment> repository;
        private readonly IEncryptionService encryptionService;
        private readonly IDatabaseRepository<Order> ordersRepository;
        private readonly IOrdersTransactionalRepository transactionsRepository;
        private readonly STCPayoutPaymentConfiguration configuration;
        private readonly IStringLocalizer<BackgroundServicesResources> localizer;
        private readonly IDatabaseRepository<Captain> captainsRepository;
        private readonly INotificationStorageService notificationStorage;
        private readonly INotificationService notificationService;
        private readonly ILogger<STCPayPayoutService> logger;

        public STCPayPayoutService(HttpClient client,
            IDatabaseRepository<CaptainPayment> repository,
            IEncryptionService encryptionService,
            IDatabaseRepository<Order> ordersRepository,
            IOrdersTransactionalRepository transactionsRepository,
            IOptions<STCPayoutPaymentConfiguration> configuration,
            IStringLocalizer<BackgroundServicesResources> localizer,
            IDatabaseRepository<Captain> captainsRepository,
            INotificationStorageService notificationStorage,
            INotificationService notificationService,
            ILogger<STCPayPayoutService> logger)
        {
            this.client = client;
            this.repository = repository;
            this.encryptionService = encryptionService;
            this.ordersRepository = ordersRepository;
            this.transactionsRepository = transactionsRepository;
            this.configuration = configuration.Value;
            this.localizer = localizer;
            this.captainsRepository = captainsRepository;
            this.notificationStorage = notificationStorage;
            this.notificationService = notificationService;
            this.logger = logger;
        }

        public async Task<bool> SendCaptainPaymentAsync(Captain captain, CaptainPayment captainPayment, decimal paymentAmount)
        {
            try
            {
                ObjectId paymentItemId = ObjectId.GenerateNewId();

                Payment payment = new Payment()
                {
                    MobileNumber = captain.MobileNumber,
                    ItemReference = paymentItemId.ToString(),
                    Amount = paymentAmount
                };

                string description = string.Format(localizer["captainPayoutEn"], captain.Name);
                string descriptionAr = string.Format(localizer["captainPayoutAr"], captain.Name);

                StcPayPayoutRequestModel model = new StcPayPayoutRequestModel()
                {
                    PaymentOrderRequestMessage = new PaymentOrder()
                    {
                        CustomerReference = captainPayment.Id.ToString(),
                        Description = description,
                        DescriptionAr = descriptionAr,
                        ValueDate = captainPayment.PaymentTime.ToString("yyyyMMdd", CultureInfo.InvariantCulture),
                        Payments = new List<Payment>()
                        {
                            payment
                        }
                    }
                };

                string url = string.Format(CultureInfo.InvariantCulture, configuration.STCPayoutUrl, "PaymentOrderPay");

                string json = await JsonConvertUtils.SerializeAsync(model);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content, new());

                //string jobId = $"payout_{captainPayment.Id}";

                string checkPayoutJobId = $"check_payout_{captainPayment.Id}";

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, captainPayment.OrderId);

                PaymentDetails paymentDetails = new PaymentDetails()
                {
                    PaymentMethod = PaymentMethod.StcPay,
                    PaymentGateway = PaymentGateway.StcPay,
                    PaymentTime = DateTime.UtcNow,
                };

                if (result?.statusCode != HttpStatusCode.OK)
                {
                    Dictionary<string, object> responseData = await JsonConvertUtils
                        .DeserializeOrDefaultAsync<Dictionary<string, object>>(result?.response);

                    if (responseData?.ContainsKey("Code") == true)
                    {
                        int? code = responseData["Code"] as int?;

                        if (code == 105)
                        {
                            if (captainPayment.PaymentDetails?.PaymentGatewayResponse is STCPayoutDetails)
                            {
                                STCPayoutDetails payoutDetails = captainPayment.PaymentDetails.PaymentGatewayResponse as STCPayoutDetails;

                                //Already sent payment for this request
                                RecurringJob.AddOrUpdate(checkPayoutJobId, () => CheckPaymentStatusAsync(captainPayment.OrderId.Value.ToString(),
                                    captainPayment.CaptainId.ToString(), captainPayment.Id.ToString(), payoutDetails.PaymentOrderReference, paymentAmount), Cron.MinuteInterval(1), TimeZoneInfo.Local);
                            }

                            //RecurringJobUtils.DeleteRecurringJob(jobId, logger);

                            return true;
                        }
                    }

                    if (paymentDetails.PaymentApiResponse == null)
                    {
                        paymentDetails.PaymentApiResponse = new ApiRawResponse()
                        {
                            StatusCode = result.HasValue ? (int)result.Value.statusCode : null,
                            Response = result?.response
                        };
                    }

                    return await payoutProccessFailed(captainPayment.OrderId.Value, captainPayment.Id, paymentDetails, null);
                }

                paymentDetails.PaymentApiResponse = new ApiRawResponse()
                {
                    StatusCode = result.HasValue ? (int)result.Value.statusCode : null,
                    Response = result?.response
                };

                PaymentOrderPayResponse paymentOrderResponse = await JsonConvertUtils.DeserializeAsync<PaymentOrderPayResponse>(result.Value.response);

                if (paymentOrderResponse?.PaymentOrderResponseMessage?.PaymentOrderReference == null)
                {
                    return await payoutProccessFailed(captainPayment.OrderId.Value, captainPayment.Id, paymentDetails, null);
                }

                STCPayoutDetails details = new STCPayoutDetails()
                {
                    Id = paymentItemId,
                    PaymentOrderReference = paymentOrderResponse.PaymentOrderResponseMessage.PaymentOrderReference,
                    PaymentInquiryResponse = null
                };

                paymentDetails.PaymentGatewayResponse = details;

                DatabaseOperationResult operationResult = await transactionsRepository.SentCaptainPayout(captainPayment.OrderId.Value, captainPayment.Id, paymentDetails);

                if (!operationResult.Result)
                {
                    logger.LogError(LoggingEvents.STCPayPayoutService, "Failed to save payment with id {0} and with details {1}", captainPayment.Id, result.Value.response);
                }

                RecurringJob.AddOrUpdate(checkPayoutJobId, () => CheckPaymentStatusAsync(captainPayment.OrderId.Value.ToString(),
                    captainPayment.CaptainId.ToString(), captainPayment.Id.ToString(), paymentOrderResponse.PaymentOrderResponseMessage.PaymentOrderReference, paymentAmount), Cron.MinuteInterval(1), TimeZoneInfo.Local);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.STCPayPayoutService, ex, "Failed to send STC pay payout");
            }

            return false;
        }

        public async Task<bool> CheckPaymentStatusAsync(string orderId, string captainId, string captainPaymentId, string paymentReference, decimal amount)
        {
            try
            {
                ObjectId captainpaymentObjectId = new ObjectId(captainPaymentId);

                FilterDefinition<CaptainPayment> captainPaymentFilter = Builders<CaptainPayment>.Filter
                    .Eq(cp => cp.Id, captainpaymentObjectId);

                CaptainPayment captainPayment = await repository.GetOneAsync(captainPaymentFilter);

                if (captainPayment == null)
                {
                    return false;
                }

                PaymentOrderInquiryRequestMessage paymentInquiryRequest = new PaymentOrderInquiryRequestMessage()
                {
                    PaymentOrderReference = paymentReference,
                    CustomerReference = captainPaymentId,
                };

                StcPayPayoutInquiryModel model = new StcPayPayoutInquiryModel()
                {
                    PaymentOrderInquiryRequestMessage = paymentInquiryRequest
                };

                string url = string.Format(CultureInfo.InvariantCulture, configuration.STCPayoutUrl, "PaymentOrderInquiry");

                string json = await JsonConvertUtils.SerializeAsync(model);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content, new());

                if (captainPayment.PaymentDetails == null)
                {
                    captainPayment.PaymentDetails = new PaymentDetails()
                    {
                        PaymentMethod = PaymentMethod.StcPay,
                        PaymentGateway = PaymentGateway.StcPay,
                        PaymentTime = captainPayment.PaymentTime,
                    };
                }

                captainPayment.PaymentDetails.PaymentInquiryApiResponse = new ApiRawResponse()
                {
                    StatusCode = result.HasValue ? (int)result.Value.statusCode : null,
                    Response = result?.response
                };

                string checkPayoutJobId = $"check_payout_{captainPaymentId}";

                ObjectId orderObjectId = new ObjectId(orderId);

                if (result.Value.statusCode != HttpStatusCode.OK)
                {
                    return await payoutProccessFailed(orderObjectId, captainpaymentObjectId, captainPayment.PaymentDetails, checkPayoutJobId);
                }

                PaymentInquiryResponse response = await JsonConvertUtils.DeserializeAsync<PaymentInquiryResponse>(result.Value.response);

                STCPayoutDetails payoutDetails;

                if (captainPayment.PaymentDetails.PaymentGatewayResponse != null)
                {
                    payoutDetails = captainPayment.PaymentDetails.PaymentGatewayResponse as STCPayoutDetails;
                    payoutDetails.PaymentInquiryResponse = response;
                }
                else
                {
                    payoutDetails = new STCPayoutDetails()
                    {
                        PaymentOrderReference = paymentReference,
                        PaymentInquiryResponse = response
                    };
                }

                captainPayment.PaymentDetails.PaymentGatewayResponse = payoutDetails;

                PaymentInquiry paymentInquiry = response?.PaymentOrderInquiryResponseMessage?.Payments.FirstOrDefault();

                if (paymentInquiry == null)
                {
                    logger.LogError(LoggingEvents.STCPayPayoutService, "Failed to get payment inquiry with id {0} and with details {1}", captainPaymentId, result.Value.response);

                    return await payoutProccessFailed(orderObjectId, captainpaymentObjectId, captainPayment.PaymentDetails, checkPayoutJobId);
                }

                DatabaseOperationResult updateOrderResult;

                switch (response.PaymentOrderInquiryResponseMessage.Status)
                {
                    case PaymentOrderStatus.Created:
                        break;
                    case PaymentOrderStatus.Ready:
                        logger.LogError(LoggingEvents.STCPayPayoutService, "Payment order is ready with id {0} and with details {1}", captainPaymentId, result.Value.response);

                        break;
                    case PaymentOrderStatus.Cancelled:
                        logger.LogError(LoggingEvents.STCPayPayoutService, "Payment order was cancelled with id {0} and with details {1}", captainPaymentId, result.Value.response);

                        updateOrderResult = await updateCaptainOrderDueStatus(orderObjectId, captainpaymentObjectId, CaptainOrderDuesStatus.Cancelled, captainPayment.PaymentDetails);

                        if (!updateOrderResult.Result)
                        {
                            return false;
                        }

                        RecurringJobUtils.DeleteRecurringJob(checkPayoutJobId, logger);

                        return false;
                    case PaymentOrderStatus.Processed:
                        logger.LogError(LoggingEvents.STCPayPayoutService, "Payment order was processed with id {0} and with details {1}", captainPaymentId, result.Value.response);

                        break;
                    case PaymentOrderStatus.Processing:
                        logger.LogError(LoggingEvents.STCPayPayoutService, "Payment order is being processed with id {0} and with details {1}", captainPaymentId, result.Value.response);

                        break;
                    default:
                        logger.LogError(LoggingEvents.STCPayPayoutService, "Unkown payment order status with id {0} and with details {1}", captainPaymentId, result.Value.response);

                        return await payoutProccessFailed(orderObjectId, captainpaymentObjectId, captainPayment.PaymentDetails, checkPayoutJobId);
                }

                ObjectId captainObjectId = new ObjectId(captainId);

                switch (paymentInquiry.Status)
                {
                    case PaymentInquiryStatus.Created:
                        logger.LogError(LoggingEvents.STCPayPayoutService, "Payment item was created with id {0} and with details {1}", captainPaymentId, result.Value.response);

                        return false;
                    case PaymentInquiryStatus.Ready:
                        logger.LogError(LoggingEvents.STCPayPayoutService, "Payment item is ready with id {0} and with details {1}", captainPaymentId, result.Value.response);

                        return false;
                    case PaymentInquiryStatus.CustomerInformed:
                        logger.LogError(LoggingEvents.STCPayPayoutService, "Payment item failed because captain doesn't have STC Pay account on his mobile number with id {0} and with details {1}", captainPaymentId, result.Value.response);

                        string cancelPayoutJobId = $"cancel_payout_{captainPaymentId}";

                        RecurringJobUtils.AddOrUpdateThenTrigger(cancelPayoutJobId, () => CancelCaptainPaymentAsync(captainPaymentId), Cron.MinuteInterval(3), logger, TimeZoneInfo.Local);

                        updateOrderResult = await updateCaptainOrderDueStatus(orderObjectId, captainpaymentObjectId, CaptainOrderDuesStatus.Cancelling, captainPayment.PaymentDetails);

                        RecurringJobUtils.DeleteRecurringJob(checkPayoutJobId, logger);

                        AppNotification payoutFailedAppNotification = new AppNotification()
                        {
                            ArabicTitle = localizer["appName"],
                            EnglishTitle = localizer["appName"],
                            ArabicMessage = localizer["captainPayoutFailedAr"],
                            EnglishMessage = localizer["captainPayoutFailedEn"],
                            Link = null,
                            IsRead = false,
                            Time = DateTime.UtcNow
                        };

                        await notifyCaptainAsync(captainObjectId, Notifications.CaptainSTCPayPayoutFailed, payoutFailedAppNotification);

                        return false;
                    case PaymentInquiryStatus.Paid:
                        break;
                    case PaymentInquiryStatus.Cancelled:
                        logger.LogError(LoggingEvents.STCPayPayoutService, "Payment item was cancelled with id {0} and with details {1}", captainPaymentId, result.Value.response);

                        updateOrderResult = await updateCaptainOrderDueStatus(orderObjectId, captainpaymentObjectId, CaptainOrderDuesStatus.Cancelled, captainPayment.PaymentDetails);

                        if (!updateOrderResult.Result)
                        {
                            return false;
                        }

                        RecurringJobUtils.DeleteRecurringJob(checkPayoutJobId, logger);

                        return false;
                    case PaymentInquiryStatus.ProcessingPayment:
                        logger.LogError(LoggingEvents.STCPayPayoutService, "Payment item is being processed with id {0} and with details {1}", captainPaymentId, result.Value.response);

                        return false;
                    case PaymentInquiryStatus.PaymentFailed:
                        logger.LogError(LoggingEvents.STCPayPayoutService, "Payment item failed with id {0} and with details {1}", captainPaymentId, result.Value.response);

                        return await payoutProccessFailed(orderObjectId, captainpaymentObjectId, captainPayment.PaymentDetails, checkPayoutJobId);
                    case PaymentInquiryStatus.FailedValidation:
                        logger.LogError(LoggingEvents.STCPayPayoutService, "Payment item failed because of validation error with id {0} and with details {1}", captainPaymentId, result.Value.response);

                        return await payoutProccessFailed(orderObjectId, captainpaymentObjectId, captainPayment.PaymentDetails, checkPayoutJobId);
                    default:
                        logger.LogError(LoggingEvents.STCPayPayoutService, "Unkown payment item status with id {0} and with details {1}", captainPaymentId, result.Value.response);

                        return await payoutProccessFailed(orderObjectId, captainpaymentObjectId, captainPayment.PaymentDetails, checkPayoutJobId);
                }

                CaptainDue captainDue = new CaptainDue()
                {
                    CaptainId = captainObjectId,
                    OrderId = orderObjectId,
                    SerialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant(),
                    Amount = amount,
                    TimeAdded = DateTime.UtcNow,
                    DueType = CaptainDueType.PaidDues
                };

                DatabaseOperationResult operationResult = await transactionsRepository.CaptainPayoutSucceeded(orderObjectId, captainpaymentObjectId, captainPayment.PaymentDetails, captainDue);

                if (!operationResult.Result)
                {
                    logger.LogError(LoggingEvents.STCPayPayoutService, "Failed to save due with id {0} and with details {1}", captainPaymentId, result.Value.response);

                    return false;
                };

                RecurringJobUtils.DeleteRecurringJob(checkPayoutJobId, logger);

                AppNotification payoutSucceededAppNotification = new AppNotification()
                {
                    ArabicTitle = localizer["appName"],
                    EnglishTitle = localizer["appName"],
                    ArabicMessage = string.Format(localizer["captainStcPayPayoutMessageAr"], captainDue.Amount, localizer["currencySymbolAr"]),
                    EnglishMessage = string.Format(localizer["captainStcPayPayoutMessageEn"], captainDue.Amount, localizer["currencySymbolEn"]),
                    Link = null,
                    IsRead = false,
                    Time = DateTime.UtcNow
                };

                await notifyCaptainAsync(captainObjectId, Notifications.DeductedBalanceFromWallet, payoutSucceededAppNotification);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.STCPayPayoutService, ex, "Failed to send STC pay payout");
            }

            return false;
        }

        private async Task notifyCaptainAsync(ObjectId captainId, string eventName, AppNotification appNotification)
        {
            FilterDefinition<Captain> filter = Builders<Captain>.Filter.Eq(c => c.Id, captainId);

            ProjectionDefinition<Captain, AccountNotificationInfo> projection = Builders<Captain>.Projection.As<AccountNotificationInfo>();

            AccountNotificationInfo captainInfo = await captainsRepository.GetOneAsAsync(filter, projection);

            if (captainInfo?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, eventName },
                    { Notifications.Uid, captainInfo.Uid.ToString() }
                };

                appNotification.Data = dataPayload;

                BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(captainInfo.Id, appNotification));

                if (!string.IsNullOrWhiteSpace(captainInfo?.Token))
                {
                    NotificationPayload notificationPayload;

                    if (captainInfo.Language == Application.EnglishLanguage)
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

                    BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(notificationPayload, dataPayload, captainInfo.Token, null, null));
                }
            }
        }

        public async Task<bool> CancelCaptainPaymentAsync(string captainPaymentId)
        {
            try
            {
                ObjectId captainPaymentObjectId = new ObjectId(captainPaymentId);

                FilterDefinition<CaptainPayment> captainPaymentFilter = Builders<CaptainPayment>.Filter.Eq(cp => cp.Id, captainPaymentObjectId);

                CaptainPayment captainPayment = await repository.GetOneAsync(captainPaymentFilter);

                STCPayoutDetails details = captainPayment.PaymentDetails.PaymentGatewayResponse as STCPayoutDetails;

                string cancelPayoutJobId = $"cancel_payout_{captainPayment.Id}";

                if (details == null)
                {
                    logger.LogWarning(LoggingEvents.STCPayPayoutService, "Failed to cancel STC pay payout with id {0}, STC Pay details have null value", captainPaymentId);

                    RecurringJobUtils.DeleteRecurringJob(cancelPayoutJobId, logger);

                    return false;
                }

                PaymentOrderCancelRequestMessage paymentCancelRequest = new PaymentOrderCancelRequestMessage()
                {
                    PaymentOrderReference = details.PaymentOrderReference,
                    CustomerReference = captainPayment.Id.ToString(),
                };

                StcPayPayoutCancelModel model = new StcPayPayoutCancelModel()
                {
                    PaymentOrderCancelRequestMessage = paymentCancelRequest
                };

                string url = string.Format(CultureInfo.InvariantCulture, configuration.STCPayoutUrl, "PaymentOrderCancel");

                string json = await JsonConvertUtils.SerializeAsync(model);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content, new());

                captainPayment.PaymentDetails.PaymentCancellationApiResponse = new ApiRawResponse()
                {
                    StatusCode = result.HasValue ? (int)result.Value.statusCode : null,
                    Response = result?.response
                };

                if (result.Value.statusCode != HttpStatusCode.OK)
                {
                    return await payoutProccessFailed(captainPayment.OrderId.Value, captainPayment.Id, captainPayment.PaymentDetails, cancelPayoutJobId);
                }

                PaymentCancelResponse response = await JsonConvertUtils.DeserializeAsync<PaymentCancelResponse>(result.Value.response);

                CancelledPaymentItem cancelledPaymentItem = response?.PaymentOrderCancelResponseMessage?.Payments.FirstOrDefault();

                if (cancelledPaymentItem == null)
                {
                    logger.LogError(LoggingEvents.STCPayPayoutService, "Failed to cancel payment with id {0} and with details {1}", captainPayment.Id, result.Value.response);

                    return await payoutProccessFailed(captainPayment.OrderId.Value, captainPayment.Id, captainPayment.PaymentDetails, cancelPayoutJobId);
                }

                switch (cancelledPaymentItem.Status)
                {
                    case PaymentInquiryStatus.Cancelled:
                        break;
                    case PaymentInquiryStatus.Ready:
                        logger.LogError(LoggingEvents.STCPayPayoutService, "Payment item wasn't cancelled with id {0} and with details {1}", captainPayment.Id, result.Value.response);

                        return false;
                }

                DatabaseOperationResult operationResult = await updateCaptainOrderDueStatus(captainPayment.OrderId.Value, captainPayment.Id, CaptainOrderDuesStatus.Cancelled, captainPayment.PaymentDetails);

                if (operationResult.Result && operationResult.IsModified)
                {
                    RecurringJobUtils.DeleteRecurringJob(cancelPayoutJobId, logger);

                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.STCPayPayoutService, ex, "Failed to cancel STC pay payout with id {0}", captainPaymentId);
            }

            return false;
        }

        private async Task<bool> payoutProccessFailed(ObjectId orderId, ObjectId captainPaymentId, PaymentDetails paymentDetails, string jobId)
        {
            DatabaseOperationResult updateOrderResult = await updateCaptainOrderDueStatus(orderId, captainPaymentId, CaptainOrderDuesStatus.ErrorOccurred, paymentDetails);

            if (!updateOrderResult.Result)
            {
                return false;
            }

            if (jobId != null)
            {
                RecurringJobUtils.DeleteRecurringJob(jobId, logger);
            }

            return false;
        }

        private async Task<DatabaseOperationResult> updateCaptainOrderDueStatus(ObjectId orderId, ObjectId captainPaymentId, CaptainOrderDuesStatus status, PaymentDetails paymentDetails)
        {
            DatabaseOperationResult updateOrderResult = await transactionsRepository.UpdateCaptainPayoutStatus(orderId, captainPaymentId, status, paymentDetails);

            return updateOrderResult;
        }

        private async Task<(HttpStatusCode statusCode, string response)?> performRequestAsync(string url, HttpMethod method, HttpContent content,
               Dictionary<string, string> headers)
        {
            try
            {
                using var request = new HttpRequestMessage(method, url);
                request.Headers.TryAddWithoutValidation(name: "X-ClientCode", value: configuration.ClientMID);

                foreach (var header in headers)
                {
                    request.Headers.TryAddWithoutValidation(name: header.Key, value: header.Value);
                }

                if (content != null)
                    request.Content = content;

                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead);
                string serverResponse = await response.Content.ReadAsStringAsync();

                bool result = response.IsSuccessStatusCode;

                if (!result)
                {
                    logger.LogWarning(LoggingEvents.STCPayPayoutService, string.Format(provider: CultureInfo.InvariantCulture,
                        "Failed STC Pay api call Http Response code: {0} Server Response: {1}", response.StatusCode, serverResponse));
                }

                return new(response.StatusCode, serverResponse);
            }
            catch (Exception ex)
            {
                logger.LogWarning(eventId: LoggingEvents.STCPayPayoutService, ex, "Failed STC Pay api call!");
            }

            return null;
        }

        public void Dispose()
        {
            try
            {
                client.Dispose();
            }
            catch (Exception ex)
            {
                logger.LogWarning(eventId: LoggingEvents.STCPayPayoutService, ex, "Failed to dispose http client");
            }
        }
    }
}
