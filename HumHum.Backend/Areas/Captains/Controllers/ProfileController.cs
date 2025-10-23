using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Captains;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using PhoneNumbers;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Captains.Controllers
{
    [Area("Captains")]
    [Authorize(AuthenticationSchemes = Global.CaptainsScheme, Policy = Global.CaptainPolicy, Roles = Global.CaptainRole)]
    public class ProfileController : Controller
    {
        private readonly IDatabaseRepository<Captain> captainsRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public ProfileController(IDatabaseRepository<Captain> captainsRepository, IAccountService accountService,
            IStringLocalizer<SharedResource> localizer)
        {
            this.captainsRepository = captainsRepository;
            this.accountService = accountService;
            this.localizer = localizer;
        }

        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> GetCaptain([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromForm] string Token)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain;

            if (string.IsNullOrWhiteSpace(Token))
            {
                captain = await captainsRepository.GetOneAsync(filter);
            }
            else
            {
                UpdateDefinition<Captain> update = Builders<Captain>.Update
                    .Set(c => c.Token, Token);

                DatabaseOperationResult operationResult = await captainsRepository.FindAndUpdateOneAsync(filter, update);

                captain = operationResult.Data as Captain;
            }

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

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = captain
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> UpdateAvailability([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromForm][Required] bool? availability,
            [FromServices] IDatabaseRepository<Captain> captainsRepository,
            [FromServices] ICaptainsAvailabilityService captainsAvailabilityService,
            [FromServices] IAccountService accountService,
            [FromServices] IStringLocalizer<SharedResource> localizer)
        {
            ApiResponse apiResponse;

            if (!ModelState.IsValid)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new List<string>() { localizer["errorInvalidInput"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            bool checkIsFree = availability != true;

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain, checkIsFree: checkIsFree);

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

            DatabaseOperationResult operationResult = await captainsAvailabilityService.UpdateAvailability(captain.Id, availability.Value);

            if (operationResult.Result && operationResult.IsModified)
            {
                apiResponse = new ApiResponse()
                {
                    Code = ApiCodes.Success,
                };

                return new JsonResult(apiResponse);
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Data = localizer["errorGeneral"]
                };
            }

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [JsonModelFilter(typeof(CaptainUpdateProfileModel), true, new string[] { })]
        public async Task<JsonResult> UpdateProfile([FromHeader(Name = Application.UidHeader)] string Uid,
          CaptainUpdateProfileModel Model, [FromServices] IRedisStorageRepository settingsRepository,
          [FromServices] IFilesService filesService, [FromServices] IStorageService storageService)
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

            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(Model.MobileNumber, "SA");

            var update = Builders<Captain>.Update
                .Set(c => c.Email, Model.Email);

            IFormFile profilePhoto = Request.Form?.Files.Where(file => file.Name == Parameters.ProfilePhoto).FirstOrDefault();

            if (profilePhoto != null)
            {
                string fileName = filesService.CreateFileName(captain.Id.ToString(), profilePhoto);

                var uploadResult = await storageService.StoreFileAsync(storageService.GetConfiguration().CaptainsContainer,
                    fileName, profilePhoto);

                if (!uploadResult.result)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.UploadError,
                        Messages = new() { localizer["errorUploadProfilePhoto"] }
                    };

                    return new JsonResult(apiResponse);
                }

                update = update.Set(c => c.ProfilePhoto, uploadResult.url);
            }

            DatabaseOperationResult operationResult = await captainsRepository.FindAndUpdateOneAsync(filter, update);

            captain = operationResult.Data as Captain;

            if (operationResult.Result && captain != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = captain
                };

                return new JsonResult(apiResponse);
            }
            else
            {
                MongoWriteException ex = operationResult.Error as MongoWriteException;

                string innerException = ex?.InnerException?.ToString() ?? "";
                string errorMessage;

                if (innerException.IndexOf(Captain.MobileNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = localizer["errorDuplicateCaptainMobileNumber"];
                }
                else if (innerException.IndexOf(Captain.EmailUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = localizer["errorDuplicateCaptainEmail"];
                }
                else if (innerException.IndexOf(Captain.IdNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = localizer["errorDuplicateCaptainIdNumber"];
                }
                else
                {
                    errorMessage = localizer["errorGeneral"];
                }

                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { errorMessage }
                };

                return new JsonResult(apiResponse);
            }
        }

        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> ChangeLanguage([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromForm] string Language)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain, allowPendingAccount: true);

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

            if (Language != Application.ArabicLanguage && Language != Application.EnglishLanguage)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnsupportedLanguage,
                    Messages = new() { localizer["errorUnsupportedLanguage"] }
                };

                return new JsonResult(apiResponse);
            }

            UpdateDefinition<Captain> update = Builders<Captain>.Update
                .Set(c => c.Language, Language);

            DatabaseOperationResult operationResult = await captainsRepository.FindAndUpdateOneAsync(filter, update);

            captain = operationResult.Data as Captain;

            if (operationResult.Result && captain != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = captain
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };
            }

            return new JsonResult(apiResponse);
        }
    }
}
