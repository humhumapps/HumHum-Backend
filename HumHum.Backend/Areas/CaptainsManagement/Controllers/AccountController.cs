using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Spa;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Managers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.CaptainsManagement.Controllers
{
    [Area("CaptainsManagement")]
    [Authorize(AuthenticationSchemes = Global.ManagersScheme, Policy = Global.ManagerPolicy)]
    public class AccountController : Controller
    {
        private readonly IDatabaseRepository<Company> companiesRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        public AccountController(IDatabaseRepository<Company> companiesRepository, IStringLocalizer<SharedResource> localizer)
        {
            this.companiesRepository = companiesRepository;
            this.localizer = localizer;
        }

        [HttpPost]
        [AllowAnonymous]
        [ModelFilter]
        public async Task<JsonResult> LogIn([FromBody] SpaLoginModel Model)
        {
            ApiResponse apiResponse;

            FilterDefinition<Company> filter = Builders<Company>.Filter.Eq(c => c.ManagerEmail, Model.Email.ToLowerInvariant());

            ProjectionDefinition<Company, CompanyManager> projection = Builders<Company>.Projection.As<CompanyManager>();

            CompanyManager manager = await companiesRepository.GetOneAsAsync(filter, projection);

            if (manager == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountDoesNotExist,
                    Messages = new() { localizer["errorAccountNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            var passwordHasher = new PasswordHasher<CompanyManager>();

            var result = await Task.Run(() => passwordHasher.VerifyHashedPassword(manager, manager.ManagerPassword, Model.Password));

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

            ObjectId uid = ObjectId.GenerateNewId();

            UpdateDefinition<Company> update = Builders<Company>.Update
                .Set(c => c.ManagerLanguage, Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName);

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                string newHashedPassword = await Task.Run(() => passwordHasher.HashPassword(manager, Model.Password));

                update = update.Set(c => c.ManagerPassword, newHashedPassword);
            }

            filter = Builders<Company>.Filter.Eq(c => c.Id, manager.Id);

            DatabaseOperationResult operationResult = await companiesRepository.FindAsAndUpdateOneAsync(filter, update, projection);

            manager = operationResult.Data as CompanyManager;

            if (manager == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            var userIdentity = new ClaimsIdentity(authenticationType: Global.ManagersScheme, nameType: ClaimTypes.Name, roleType: Global.ManagerRole);

            userIdentity.AddClaim(claim: new Claim(Parameters.Id, manager.Id.ToString()));
            userIdentity.AddClaim(claim: new Claim(ClaimTypes.Name, manager.ManagerName));
            userIdentity.AddClaim(claim: new Claim(ClaimTypes.Email, manager.ManagerEmail));
            userIdentity.AddClaim(claim: new Claim(ClaimTypes.Role, Global.ManagerRole));

            ClaimsPrincipal principal = new ClaimsPrincipal(userIdentity);
            await HttpContext.SignInAsync(Global.ManagersScheme, principal, new AuthenticationProperties { IsPersistent = true });

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = manager,
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> GetManager([FromHeader] string Id,
            [FromForm] string Token)
        {
            ApiResponse apiResponse;

            ObjectId id = new ObjectId(Id);

            FilterDefinition<Company> filter = Builders<Company>.Filter.Eq(c => c.Id, id);

            ProjectionDefinition<Company, CompanyManager> projection = Builders<Company>.Projection.As<CompanyManager>();

            CompanyManager manager;

            if (string.IsNullOrWhiteSpace(Token))
            {
                manager = await companiesRepository.GetOneAsAsync(filter, projection);
            }
            else
            {
                UpdateDefinition<Company> update = Builders<Company>.Update
                    .Set(c => c.Token, Token);

                DatabaseOperationResult operationResult = await companiesRepository.FindAsAndUpdateOneAsync(filter, update, projection);
                manager = operationResult.Data as CompanyManager;
            }

            if (manager == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountDoesNotExist,
                    Messages = new() { localizer["errorAccountNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = manager
            };

            return new JsonResult(apiResponse);
        }
    }
}
