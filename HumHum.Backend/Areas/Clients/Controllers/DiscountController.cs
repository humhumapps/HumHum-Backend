using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Clients.Orders;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Admins;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Clients.Controllers
{
    [Area("Clients")]
    [Authorize(AuthenticationSchemes = Global.ClientsScheme, Policy = Global.ClientPolicy, Roles = Global.ClientRole)]
    public class DiscountController : Controller
    {
        private readonly IDatabaseRepository<Client> clientsRepository;
        private readonly IDatabaseRepository<Order> ordersRepository;
        private readonly IRedisStorageRepository redis;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public DiscountController(IDatabaseRepository<Client> clientsRepository,
            IDatabaseRepository<Order> ordersRepository,
            IRedisStorageRepository redis,
            IAccountService accountService,
            IStringLocalizer<SharedResource> localizer)
        {
            this.clientsRepository = clientsRepository;
            this.ordersRepository = ordersRepository;
            this.redis = redis;
            this.accountService = accountService;
            this.localizer = localizer;
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> UseCoupon([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] UseCouponModel Model, [FromServices] IDatabaseRepository<Coupon> couponsRepository,
            [FromServices] IFeesCalculator fareCalculator)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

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

            Expression<Func<Coupon, bool>> couponFilter = c => c.SerialNumber == Model.Coupon;

            Coupon coupon = await couponsRepository.GetOneAsync(couponFilter);

            if (coupon == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.CouponNotFound,
                    Messages = new List<string>() { localizer["errorIncorrectCoupon"].Value }
                };

                return new JsonResult(apiResponse);
            }

            if (!coupon.IsActive)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InactiveCoupon,
                    Messages = new List<string>() { localizer["errorInactiveCoupon"].Value }
                };

                return new JsonResult(apiResponse);
            }

            if (coupon.Clients?.Any(c => c == client.Id) == true)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.ClientUsedCoupon,
                    Messages = new List<string>() { localizer["errorClientUsedCoupon"].Value }
                };

                return new JsonResult(apiResponse);
            }

            if (coupon.RemainingUsage < 1)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.CouponExceededUsageLimit,
                    Messages = new List<string>() { localizer["errorUsedCoupon"].Value }
                };

                return new JsonResult(apiResponse);
            }

            if (coupon.IsForNewClients && client.OrdersCount > 0)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.CouponForNewClients,
                    Messages = new List<string>() { localizer["errorNewClientsCoupon"] }
                };

                return new JsonResult(apiResponse);
            }

            if (coupon.BeginningDate != null)
            {
                TimeZoneInfo timeZone = TimeZoneInfo.FindSystemTimeZoneById(Application.LocalTimeZoneIdentifier);

                DateTime now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone);

                if (now < coupon.BeginningDate)
                {
                    string errorMessage = string.Format(localizer["errorCouponBeginningDate"], coupon.BeginningDate.Value.ToString(Formats.DisplayDateTime));

                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.ExpiredCoupon,
                        Messages = new List<string>() { errorMessage }
                    };

                    return new JsonResult(apiResponse);
                }
            }

            if (coupon.ExpirationDate != null)
            {
                TimeZoneInfo timeZone = TimeZoneInfo.FindSystemTimeZoneById(Application.LocalTimeZoneIdentifier);

                DateTime now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone);

                if (now > coupon.ExpirationDate)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.ExpiredCoupon,
                        Messages = new List<string>() { localizer["errorExpiredCoupon"] }
                    };

                    return new JsonResult(apiResponse);
                }
            }

            if (coupon.UnregisteredClients?.Count > 0)
            {
                bool doesExist = coupon.UnregisteredClients.Any(c => c == client.MobileNumber);

                if (!doesExist)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.UnavailableCoupon,
                        Messages = new List<string>() { localizer["errorCouponUnavailable"] }
                    };

                    return new JsonResult(apiResponse);
                }
            }

            ObjectId orderObjectId = new ObjectId(Model.OrderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                .Include(o => o.ClientId)
                .Include(o => o.StoreId)
                .Include(o => o.OrderType)
                .Include(o => o.ProductsPrice)
                .Include(o => o.DeliveryPrice)
                .Include(o => o.CaptainDeliveryPrice)
                .Include(o => o.Coupon)
                .Include(o => o.Offer)
                .Include(o => o.Wallet)
                .Include(o => o.NetAmount);

            Order order = await ordersRepository.GetOneAsync(orderFilter, orderProjection);

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (coupon.PurchaseAmount != null)
            {
                if (order.OrderType != OrderType.HasCart)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.CouponMustUsedWithCartOrder,
                        Messages = new() { localizer["errorCartCoupon"] }
                    };

                    return new JsonResult(apiResponse);
                }

                if (order.ProductsPrice < coupon.PurchaseAmount.Value)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.CartIsLessThanCouponPurchaseAmount,
                        Messages = new() { localizer["errorCouponPurchaseAmount"] }
                    };

                    return new JsonResult(apiResponse);
                }
            }

            if (order.ClientId != client.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherClientOrder,
                    Messages = new() { localizer["errorOtherClientOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (coupon.TargetStores?.Count > 0)
            {
                if (order.StoreId == null || !coupon.TargetStores.Contains(order.StoreId.Value))
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.UnTargetedStoreByCoupon,
                        Messages = new List<string>() { localizer["errorUntargetedStoreByCoupon"] }
                    };

                    return new JsonResult(apiResponse);
                }
            }

            if (order.Coupon != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AlreadyUsedCouponForOrder,
                    Messages = new List<string>() { localizer["errorAlreadyUsedCouponInOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            bool allowMultipleDiscounts = (bool)await redis.GetRedisValueAsync(nameof(SettingsViewModel.AllowMultipleDiscounts), false);

            if (order.Offer != null && !allowMultipleDiscounts)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OfferWasAppliedOnOrder,
                    Messages = new List<string>() { localizer["errorOfferWasAppliedOnOrder"].Value }
                };

                return new JsonResult(apiResponse);
            }

            if (order.Wallet != null && !allowMultipleDiscounts)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AlreadyUsedWalletCredit,
                    Messages = new List<string>() { localizer["errorAlreadyUsedWalletInOrder"].Value }
                };

                return new JsonResult(apiResponse);
            }

            order = fareCalculator.UseCoupon(order, coupon);

            Expression<Func<Order, bool>> clientOrderFilter = o => o.Id == orderObjectId && o.ClientId == client.Id;

            UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                .Set(o => o.Coupon, order.Coupon)
                .Set(o => o.NetAmount, order.NetAmount);

            DatabaseOperationResult operation = await ordersRepository.FindAndUpdateOneAsync(clientOrderFilter, orderUpdate);

            if (operation.Result && operation.IsModified)
            {
                order = operation.Data as Order;

                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = order
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new List<string>() { localizer["errorGeneral"] }
                };
            }

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> UseWalletCredit([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] UseWalletCreditModel Model, [FromServices] IFeesCalculator fareCalculator)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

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

            if (Model.Amount > client.Wallet)
            {
                string walletCreditError = string.Format(localizer["errorInsufficientWalletCredit"], client.Wallet);

                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InsufficientWalletCredit,
                    Messages = new() { walletCreditError }
                };

                return new JsonResult(apiResponse);
            }

            Expression<Func<Order, bool>> orderFilter = o => o.ClientId == client.Id && o.Wallet != null
                && (o.OrderStatus == OrderStatus.Confirmed || o.OrderStatus == OrderStatus.AcceptedByCaptain || o.OrderStatus == OrderStatus.CaptainPickedUp);

            long count = await ordersRepository.CountAsync(orderFilter);

            if (count > 0)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId orderObjectId = new ObjectId(Model.OrderId);

            orderFilter = o => o.Id == orderObjectId;

            ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                .Include(o => o.ClientId)
                .Include(o => o.ProductsPrice)
                .Include(o => o.DeliveryPrice)
                .Include(o => o.CaptainDeliveryPrice)
                .Include(o => o.Coupon)
                .Include(o => o.Offer)
                .Include(o => o.Wallet);

            Order order = await ordersRepository.GetOneAsync(orderFilter, orderProjection);

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.ClientId != client.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherClientOrder,
                    Messages = new() { localizer["errorOtherClientOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.Wallet != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AlreadyUsedWalletCredit,
                    Messages = new List<string>() { localizer["errorAlreadyUsedWalletInOrder"].Value }
                };

                return new JsonResult(apiResponse);
            }

            bool allowMultipleDiscounts = (bool)await redis.GetRedisValueAsync(nameof(SettingsViewModel.AllowMultipleDiscounts), false);

            if (order.Coupon != null && !allowMultipleDiscounts)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AlreadyUsedCouponForOrder,
                    Messages = new List<string>() { localizer["errorAlreadyUsedCouponInOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.Offer != null && !allowMultipleDiscounts)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OfferWasAppliedOnOrder,
                    Messages = new List<string>() { localizer["errorOfferWasAppliedOnOrder"].Value }
                };

                return new JsonResult(apiResponse);
            }

            if (Model.Amount > order.DeliveryPrice)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.WalletAmountExceededDeliveryPrice,
                    Messages = new() { localizer["errorWalletCreditExceededDeliveryPrice"] }
                };

                return new JsonResult(apiResponse);
            }

            order = fareCalculator.UseWalletCredit(order, Model.Amount);

            Expression<Func<Order, bool>> clientOrderFilter = o => o.Id == orderObjectId && o.ClientId == client.Id;

            UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                .Set(o => o.Wallet, order.Wallet)
                .Set(o => o.NetAmount, order.NetAmount);

            DatabaseOperationResult operation = await ordersRepository.FindAndUpdateOneAsync(clientOrderFilter, orderUpdate);

            if (operation.Result && operation.IsModified)
            {
                order = operation.Data as Order;

                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = order
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new List<string>() { localizer["errorGeneral"].Value }
                };
            }

            return new JsonResult(apiResponse);
        }

        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetWalletCredit([FromHeader(Name = Application.UidHeader)] string Uid)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Values = new()
                    {
                        { Parameters.WalletBalance, client.Wallet }
                    }
                };
            }

            return new JsonResult(apiResponse);
        }
    }
}
