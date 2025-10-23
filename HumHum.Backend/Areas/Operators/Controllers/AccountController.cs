using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Spa;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Operators.Controllers
{
    [Area("Operators")]
    [Authorize(AuthenticationSchemes = Global.AdminsScheme, Policy = Global.AdminPolicy)]
    public class AccountController : Controller
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        public AccountController(IDatabaseRepository<Admin> adminsRepository, IStringLocalizer<SharedResource> localizer)
        {
            this.adminsRepository = adminsRepository;
            this.localizer = localizer;
        }

        [HttpPost]
        [AllowAnonymous]
        [ModelFilter]
        public async Task<JsonResult> LogIn([FromBody] SpaLoginModel Model)
        {
            ApiResponse apiResponse;

            FilterDefinition<Admin> filter = Builders<Admin>.Filter.Eq(a => a.Email, Model.Email.ToLowerInvariant());

            Admin admin = await adminsRepository.GetOneAsync(filter);

            if (admin == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountDoesNotExist,
                    Messages = new() { localizer["errorAdminNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            var passwordHasher = new PasswordHasher<Admin>();

            var result = await Task.Run(() => passwordHasher.VerifyHashedPassword(admin, admin.Password, Model.Password));

            if (result == PasswordVerificationResult.Failed)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectCredentials,
                    Messages = new() { localizer["errorIncorrectCredentials"] }
                };

                return new JsonResult(apiResponse);
            }

            if (!admin.IsAuthorized(Admin.OperationsPermission))
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectCredentials,
                    Messages = new() { localizer["errorUnAuthorizedAccess"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId uid = ObjectId.GenerateNewId();

            UpdateDefinition<Admin> update = Builders<Admin>.Update
                .Set(a => a.Uid, uid)
                .Set(a => a.Language, Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName);

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                string newHashedPassword = await Task.Run(() => passwordHasher.HashPassword(admin, Model.Password));

                update = update.Set(a => a.Password, newHashedPassword);
            }

            filter = Builders<Admin>.Filter.Eq(a => a.Id, admin.Id);

            DatabaseOperationResult operationResult = await adminsRepository.FindAndUpdateOneAsync(filter, update);

            admin = operationResult.Data as Admin;

            if (admin == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            var userIdentity = new ClaimsIdentity(authenticationType: Global.AdminsScheme, nameType: ClaimTypes.Name, roleType: Global.AdminRole);

            userIdentity.AddClaim(claim: new Claim(Parameters.Id, admin.Id.ToString()));
            userIdentity.AddClaim(claim: new Claim(ClaimTypes.Name, admin.Name));
            userIdentity.AddClaim(claim: new Claim(ClaimTypes.Email, admin.Email));
            userIdentity.AddClaim(claim: new Claim(Parameters.PhotoUrl, admin.ProfilePhoto ?? ""));
            userIdentity.AddClaim(claim: new Claim(ClaimTypes.Role, Global.AdminRole));
            userIdentity.AddClaim(claim: new Claim(Global.Uid, value: admin.Uid.ToString()));

            ClaimsPrincipal principal = new ClaimsPrincipal(userIdentity);
            await HttpContext.SignInAsync(Global.AdminsScheme, principal, new AuthenticationProperties { IsPersistent = true });

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = admin,
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> GetAdmin([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromForm] string Token,
            [FromServices] IHttpContextAccessor httpContextAccessor)
        {
            ApiResponse apiResponse;

            ObjectId id = new ObjectId(httpContextAccessor.HttpContext.User.FindFirst(Parameters.Id).Value);

            Expression<Func<Admin, bool>> filter = a => a.Id == id;

            Admin admin;

            if (string.IsNullOrWhiteSpace(Token))
            {
                admin = await adminsRepository.GetOneAsync(filter);
            }
            else
            {
                UpdateDefinition<Admin> update = Builders<Admin>.Update
                    .Set(a => a.Token, Token);

                DatabaseOperationResult operationResult = await adminsRepository.FindAndUpdateOneAsync(filter, update);
                admin = operationResult.Data as Admin;
            }

            if (admin == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountDoesNotExist,
                    Messages = new() { localizer["errorAccountNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (!admin.IsAuthorized(Admin.OperationsPermission))
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnAuthorizedAccess,
                    Messages = new() { localizer["errorUnAuthorizedAccess"] }
                };

                return new JsonResult(apiResponse);
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = admin
            };

            return new JsonResult(apiResponse);
        }
    }
}
