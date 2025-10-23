using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Clients;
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
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Clients.Controllers
{
    [Area("Clients")]
    [Authorize(AuthenticationSchemes = Global.ClientsScheme, Policy = Global.ClientPolicy, Roles = Global.ClientRole)]
    public class ProfileController : Controller
    {
        private readonly IDatabaseRepository<Client> clientsRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public ProfileController(IDatabaseRepository<Client> clientsRepository, IAccountService accountService,
            IStringLocalizer<SharedResource> localizer)
        {
            this.clientsRepository = clientsRepository;
            this.accountService = accountService;
            this.localizer = localizer;
        }

        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> GetClient([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromForm] string Token)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client;

            if (string.IsNullOrWhiteSpace(Token))
            {
                client = await clientsRepository.GetOneAsync(filter);
            }
            else
            {
                UpdateDefinition<Client> update = Builders<Client>.Update
                    .Set(c => c.Token, Token);

                DatabaseOperationResult operationResult = await clientsRepository.FindAndUpdateOneAsync(filter, update);

                client = operationResult.Data as Client;
            }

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

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = client
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [JsonModelFilter(typeof(ClientUpdateProfileModel), true, new string[] { })]
        public async Task<JsonResult> UpdateProfile([FromHeader(Name = Application.UidHeader)] string Uid,
          ClientUpdateProfileModel Model, [FromServices] IFilesService filesService,
          [FromServices] IStorageService storageService)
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

            var update = Builders<Client>.Update
                .Set(c => c.Name, Model.Name)
                .Set(c => c.Email, Model.Email);

            IFormFile profilePhoto = Request.Form?.Files.Where(file => file.Name == Parameters.ProfilePhoto).FirstOrDefault();

            if (profilePhoto != null)
            {
                string fileName = filesService.CreateFileName(client.Id.ToString(), profilePhoto);

                var uploadResult = await storageService.StoreFileAsync(storageService.GetConfiguration().ClientsContainer,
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

            DatabaseOperationResult operationResult = await clientsRepository.FindAndUpdateOneAsync(filter, update);

            client = operationResult.Data as Client;

            if (operationResult.Result && client != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = client
                };

                return new JsonResult(apiResponse);
            }
            else
            {
                MongoWriteException ex = operationResult.Error as MongoWriteException;

                string innerException = ex?.InnerException?.ToString() ?? "";
                string errorMessage;

                if (innerException.Contains(Client.MobileNumberUniqueIndex, StringComparison.OrdinalIgnoreCase))
                {
                    errorMessage = localizer["errorDuplicateClientMobileNumber"];
                }
                else if (innerException.Contains(Client.EmailUniqueIndex, StringComparison.OrdinalIgnoreCase))
                {
                    errorMessage = localizer["errorDuplicateClientEmail"];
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

            UpdateDefinition<Client> update = Builders<Client>.Update
                .Set(c => c.Language, Language);

            DatabaseOperationResult operationResult = await clientsRepository.FindAndUpdateOneAsync(filter, update);

            client = operationResult.Data as Client;

            if (operationResult.Result && client != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = client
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
