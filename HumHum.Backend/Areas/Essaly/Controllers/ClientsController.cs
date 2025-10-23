using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Essaly.Clients;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Essaly.Controllers
{
    [Area("Essaly")]
    [Authorize(AuthenticationSchemes = Global.ApiKeysScheme, Policy = Global.ApiKeysPolicy, Roles = Global.EssalyApiKeyRole)]
    public class ClientsController : Controller
    {
        [HttpPost]
        [ModelFilter]
        public async Task<JsonResult> AddToCoupon([FromBody] EssalyAddClientToCoupon Model,
            [FromServices] IDatabaseRepository<Coupon> couponsRepository,
            [FromServices] IStringLocalizer<SharedResource> localizer)
        {
            FilterDefinition<Coupon> filter = Builders<Coupon>.Filter.Eq(c => c.SerialNumber, Model.Coupon);

            Coupon coupon = await couponsRepository.GetOneAsync(filter);

            ApiResponse apiResponse;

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

            bool doesExist = coupon.UnregisteredClients.Any(c => c == Model.MobileNumber);

            if (doesExist)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.ClientAlreadyAddedToCoupon,
                    Messages = new List<string>() { localizer["errorClientAlreadyAddedToCoupon"] }
                };

                return new JsonResult(apiResponse);
            }

            UpdateDefinition<Coupon> couponUpdate = Builders<Coupon>.Update.Push(c => c.UnregisteredClients, Model.MobileNumber);

            DatabaseOperationResult operationResult = await couponsRepository.UpdateOneAsync(filter, couponUpdate);

            if (operationResult.Result)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Messages = new List<string>() { localizer["addedClientToCouponSuccessfully"].Value }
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
    }
}
