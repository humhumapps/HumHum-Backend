using Hangfire;
using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Driver;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Website.Pages.Captains
{
    public class FinalizePaymentModel : PageModel
    {
        private readonly IRedisDatabaseRepository redis;
        private readonly UrwayPaymentService paymentService;
        private readonly ITransactionsRepository captainsPaymentsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;
        private readonly IDatabaseRepository<Captain> captainsRepository;
        private readonly INotificationStorageService notificationStorage;
        private readonly INotificationService notificationService;
        private readonly IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer;

        public FinalizePaymentModel(IRedisDatabaseRepository redis,
            UrwayPaymentService paymentService,
            ITransactionsRepository captainsPaymentsRepository,
            IStringLocalizer<SharedResource> localizer,
            IDatabaseRepository<Captain> captainsRepository,
            INotificationStorageService notificationStorage,
            INotificationService notificationService,
            IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer)
        {
            this.redis = redis;
            this.paymentService = paymentService;
            this.captainsPaymentsRepository = captainsPaymentsRepository;
            this.localizer = localizer;
            this.captainsRepository = captainsRepository;
            this.notificationStorage = notificationStorage;
            this.notificationService = notificationService;
            this.backgroundServicesLocalizer = backgroundServicesLocalizer;
        }

        public async Task<IActionResult> OnGet(string paymentId)
        {
            if (string.IsNullOrWhiteSpace(paymentId))
            {
                return RedirectToPage("/FinishedPayment", new { Result = false, Message = localizer["errorInvalidInput"] });
            }

            RedisValue captainPaymentJson = await redis.Database.StringGetAsync(paymentId);

            if (captainPaymentJson == RedisValue.Null)
            {
                return RedirectToPage("/FinishedPayment", new { Result = false, Message = localizer["errorPaymentGeneral"] });
            }

            CaptainPayment captainPayment = await JsonConvertUtils.DeserializeAsync<CaptainPayment>(captainPaymentJson);

            if (captainPayment == null)
            {
                return RedirectToPage("/FinishedPayment", new { Result = false, Message = localizer["errorPaymentGeneral"] });
            }

            UrwayPaymentReponse gateawayResponse = captainPayment.PaymentDetails.PaymentGatewayResponse as UrwayPaymentReponse;

            UrwayPaymentReponse paymentApiResponse = await paymentService.PerformPaymentApiAction(UrwayPaymentRequest.TransactionInquiry, captainPayment.Id, captainPayment.Amount, urWayPaymentId: gateawayResponse.PayId);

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

            captainPayment.PaymentDetails.PaymentTime = DateTime.UtcNow;
            captainPayment.PaymentDetails.PaymentGateway = PaymentGateway.URWay;
            captainPayment.PaymentDetails.PaymentGatewayResponse = paymentApiResponse;
            captainPayment.PaymentDetails.PaymentMethod = PaymentUtils.GetPaymentMethod(paymentApiResponse.CardBrand);

            DatabaseOperationResult operationResult = await captainsPaymentsRepository.AddCaptainPayment(captainPayment, changeFreezedAccount: true);

            bool result = operationResult.Result;

            await redis.Database.KeyDeleteAsync(paymentId);

            if (!result)
            {
                return RedirectToPage("/FinishedPayment", new { Result = false, Message = localizer["errorPaymentGeneral"] });
            }

            FilterDefinition<Captain> captainFilter = Builders<Captain>.Filter.Eq(c => c.Id, captainPayment.CaptainId);

            ProjectionDefinition<Captain, AccountNotificationInfo> captainProjection = Builders<Captain>
                .Projection.As<AccountNotificationInfo>();

            AccountNotificationInfo captainInfo = await captainsRepository.GetOneAsAsync(captainFilter, captainProjection);

            if (captainInfo?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.AddedBalanceToWallet },
                    { Notifications.Uid, captainInfo.Uid.ToString() }
                };

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = localizer["appName"],
                    EnglishTitle = localizer["appName"],
                    ArabicMessage = string.Format(backgroundServicesLocalizer["addedToWalletMessageAr"], captainPayment.Amount,
                          backgroundServicesLocalizer["currencySymbolAr"]),
                    EnglishMessage = string.Format(backgroundServicesLocalizer["addedToWalletMessageEn"], captainPayment.Amount, backgroundServicesLocalizer["currencySymbolEn"]),
                    Link = null,
                    Data = dataPayload,
                    IsRead = false,
                    Time = DateTime.UtcNow
                };

                BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(captainInfo.Id, appNotification));

                if (!string.IsNullOrWhiteSpace(captainInfo.Token))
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

            return RedirectToPage("/FinishedPayment", new { Result = true, Message = localizer["paymentCompletedMessage"] });
        }
    }
}
