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
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Website.Pages.Clients
{
    public class FinalizePaymentModel : PageModel
    {
        private readonly IDatabaseRepository<Order> repository;
        private readonly UrwayPaymentService paymentService;
        private readonly IStringLocalizer<SharedResource> localizer;
        private readonly IDatabaseRepository<Client> clientsRepository;
        private readonly IDatabaseRepository<Captain> captainsRepository;
        private readonly INotificationStorageService notificationStorage;
        private readonly INotificationService notificationService;
        private readonly IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer;

        public FinalizePaymentModel(IDatabaseRepository<Order> repository,
            UrwayPaymentService paymentService,
            IStringLocalizer<SharedResource> localizer,
            IDatabaseRepository<Client> clientsRepository,
            IDatabaseRepository<Captain> captainsRepository,
            INotificationStorageService notificationStorage,
            INotificationService notificationService,
            IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer)
        {
            this.repository = repository;
            this.paymentService = paymentService;
            this.localizer = localizer;
            this.clientsRepository = clientsRepository;
            this.captainsRepository = captainsRepository;
            this.notificationStorage = notificationStorage;
            this.notificationService = notificationService;
            this.backgroundServicesLocalizer = backgroundServicesLocalizer;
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
                           .Include(o => o.NetAmount)
                           .Include(o => o.OrderStatus)
                           .Include(o => o.PaymentMethod)
                           .Include(o => o.PaymentDetails);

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

            UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                .Set(o => o.PaymentMethod, order.PaymentDetails.PaymentMethod)
                .Set(o => o.PaymentDetails, order.PaymentDetails)
                .Set(o => o.ClientOrderPaymentStatus, ClientOrderPaymentStatus.ElectronicPayment);

            orderFilter = o => o.Id == order.Id
                && (o.PaymentMethod == null || o.PaymentMethod == PaymentMethod.Cash);

            DatabaseOperationResult operationResult = await repository.UpdateOneAsync(orderFilter, orderUpdate);

            bool result = operationResult.Result && operationResult.IsModified;

            if (!result)
            {
                return RedirectToPage("/FinishedPayment", new { Result = false, Message = localizer["errorPaymentGeneral"] });
            }

            Expression<Func<Client, bool>> clientFilter = c => c.Id == order.ClientId;

            Client client = await clientsRepository.GetOneAsync(clientFilter);

            ProjectionDefinition<Client> clientProjection = Builders<Client>.Projection
                .Include(c => c.Name);

            Expression<Func<Captain, bool>> captainFilter = c => c.Id == order.CaptainId;

            ProjectionDefinition<Captain, AccountNotificationInfo> captainProjection = Builders<Captain>.Projection
                .As<AccountNotificationInfo>();

            AccountNotificationInfo captainInfo = await captainsRepository.GetOneAsAsync(captainFilter, captainProjection);

            if (captainInfo?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.ClientPaidForTheOrderEvent },
                    { Notifications.Uid, captainInfo.Uid.ToString() }
                };

                string paymentMethodString = PaymentUtils.GetPaymentMethodText(paymentApiResponse.CardBrand?.ToUpperInvariant(), order.PaymentDetails.PaymentMethod.Value);

                string arabicPaymentMethodString = backgroundServicesLocalizer[$"{paymentMethodString}Ar"];
                string englishPaymentMethodString = backgroundServicesLocalizer[$"{paymentMethodString}En"];

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = backgroundServicesLocalizer["appName"],
                    EnglishTitle = backgroundServicesLocalizer["appName"],
                    ArabicMessage = string.Format(backgroundServicesLocalizer["clientPaidMessageAr"], client.Name, arabicPaymentMethodString),
                    EnglishMessage = string.Format(backgroundServicesLocalizer["clientPaidMessageEn"], client.Name, englishPaymentMethodString),
                    Link = null,
                    Data = dataPayload,
                    IsRead = false,
                    Time = DateTime.UtcNow
                };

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

            return RedirectToPage("/FinishedPayment", new { Result = true, Message = localizer["paymentCompletedMessage"] });
        }
    }
}
