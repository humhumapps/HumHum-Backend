using HumHum.Backend.ApiModels;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using System;
using System.Globalization;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Captains.Controllers
{
    [Area("Captains")]
    [Authorize(AuthenticationSchemes = Global.CaptainsScheme, Policy = Global.CaptainPolicy, Roles = Global.CaptainRole)]
    public class PaymentsController : Controller
    {
        private readonly IDatabaseRepository<Captain> captainsRepository;
        private readonly IRedisDatabaseRepository redis;
        private readonly IAccountService accountService;
        private readonly UrwayPaymentService paymentService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public PaymentsController(IDatabaseRepository<Captain> captainsRepository,
            IRedisDatabaseRepository redis,
            IAccountService accountService,
            UrwayPaymentService paymentService,
            IStringLocalizer<SharedResource> localizer)
        {
            this.captainsRepository = captainsRepository;
            this.redis = redis;
            this.accountService = accountService;
            this.paymentService = paymentService;
            this.localizer = localizer;
        }

        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> StartPayment([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromServices] IEncryptionService encryptionService,
            [FromServices] IOptions<ServerConfiguration> serverConfiguration)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            bool isNegativeWalletCredit = captain.Wallet < 0M;

            if (!isNegativeWalletCredit)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.PositiveWalletCredit,
                    Messages = new() { localizer["errorPositiveWalletCredit"] }
                };

                return new JsonResult(apiResponse);
            }

            decimal amount = Math.Abs(captain.Wallet);

            ObjectId paymentId = ObjectId.GenerateNewId();

            string finalizePaymentUrl = string.Format(CultureInfo.InvariantCulture, "{0}/Captains/FinalizePayment?paymentId={1}",
                serverConfiguration.Value.WebsiteUrl, paymentId);

            UrwayPaymentReponse paymentApiResponse = await paymentService.PerformPaymentApiAction(UrwayPaymentRequest.PurchaseAction, paymentId, amount, udf2: finalizePaymentUrl);

            if (paymentApiResponse == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorPaymentGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            bool isSuccess = !string.IsNullOrWhiteSpace(paymentApiResponse.TargetUrl)
                && !string.IsNullOrWhiteSpace(paymentApiResponse.PayId);

            if (!isSuccess)
            {
                string localizedError = string.Format(localizer["errorPaymentGeneralWithCode"], paymentApiResponse?.ResponseCode);

                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizedError }
                };

                return new JsonResult(apiResponse);
            }

            DateTime paymentTime = DateTime.UtcNow;

            PaymentDetails paymentDetails = new PaymentDetails()
            {
                PaymentGateway = PaymentGateway.URWay,
                PaymentGatewayResponse = paymentApiResponse,
                PaymentTime = paymentTime,
            };

            CaptainPayment captainPayment = new CaptainPayment()
            {
                Id = paymentId,
                CaptainId = captain.Id,
                SerialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant(),
                Amount = amount,
                PaymentTime = paymentTime,
                PaymentType = CaptainPaymentType.PlatformFeesPayment,
                PaymentDetails = paymentDetails
            };

            string json = await JsonConvertUtils.SerializeAsync(captainPayment);

            bool isSaved = await redis.Database.StringSetAsync(paymentId.ToString(), json, TimeSpan.FromDays(3));

            if (isSaved)
            {
                string checkoutUrl = string.Format(CultureInfo.InvariantCulture, "{0}?paymentid={1}",
                   paymentApiResponse.TargetUrl, paymentApiResponse.PayId);

                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Values = new() {
                        { Parameters.CheckoutUrl, checkoutUrl },
                        { Parameters.FinalizePaymentUrl, finalizePaymentUrl }
                    }
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorPaymentGeneral"] }
                };
            }

            return new JsonResult(apiResponse);
        }
    }
}
