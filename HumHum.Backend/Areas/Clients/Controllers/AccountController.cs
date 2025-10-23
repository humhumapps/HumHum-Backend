using Asp.Versioning;
using Hangfire;
using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Account;
using HumHum.Backend.ApiModels.Clients.Accounts;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using PhoneNumbers;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Clients.Controllers.V1
{
    [Area("Clients")]
    [ApiVersion(1.0)]
    [Authorize(AuthenticationSchemes = Global.ClientsScheme, Policy = Global.ClientPolicy, Roles = Global.ClientRole)]
    public class AccountController : Controller
    {
        private readonly IDatabaseRepository<Client> clientsRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public AccountController(IDatabaseRepository<Client> clientsRepository, IAccountService accountService,
            IStringLocalizer<SharedResource> localizer)
        {
            this.clientsRepository = clientsRepository;
            this.accountService = accountService;
            this.localizer = localizer;
        }

        [HttpPost]
        [AllowAnonymous]
        [ModelFilter]
        public async Task<JsonResult> LogIn([FromBody] LoginModel Model,
            [FromServices] ISmsVerificationService verificationService,
            [FromServices] IJwtFactory jwtFactory)
        {
            ApiResponse apiResponse;

            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(Model.MobileNumber, "SA");

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            Expression<Func<Client, bool>> filter = c => c.MobileNumber == formattedMobileNumber;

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

            PasswordHasher<Client> passwordHasher = new PasswordHasher<Client>();

            PasswordVerificationResult result = await Task.Run(() => passwordHasher.VerifyHashedPassword(client, client.Password, Model.Password));

            if (result == PasswordVerificationResult.Failed)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectCredentials,
                    Messages = new() { localizer["errorIncorrectAppCredentials"] }
                };

                return new JsonResult(apiResponse);
            }

            if (!client.VerifiedMobileNumber)
            {
                apiResponse = await verificationService.SendClientVerificationAsync(formattedMobileNumber, Model.DeviceId);

                if (!apiResponse.Error)
                {
                    apiResponse.Error = true;
                    apiResponse.Code = ApiCodes.UnVerifiedMobileNumber;
                }

                return new JsonResult(apiResponse);
            }

            ObjectId uid = ObjectId.GenerateNewId();

            UpdateDefinition<Client> update = Builders<Client>.Update
                .Set(c => c.DeviceType, (DeviceType)Model.DeviceType)
                .Set(c => c.Token, Model.Token)
                .Set(c => c.Uid, uid)
                .Set(c => c.Language, Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName);

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                string newHashedPassword = await Task.Run(() => passwordHasher.HashPassword(client, Model.Password));

                update = update.Set(c => c.Password, newHashedPassword);
            }

            DatabaseOperationResult operationResult = await clientsRepository.FindAndUpdateOneAsync(filter, update);

            client = operationResult.Data as Client;

            if (client == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            ClaimsIdentity identity = jwtFactory.GenerateClaimsIdentity(client.Id.ToString(), client.Uid.ToString(), Global.ClientRole,
                client.MobileNumber, Global.ClientsScheme);

            string sessionToken = await jwtFactory.GetClientTokenAsync(client.MobileNumber, identity);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = client,
                Values = new() { { Parameters.SessionToken, sessionToken } }
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AllowAnonymous]
        [JsonModelFilter(typeof(SignUpModel), false, new string[] { })]
        public async Task<JsonResult> SignUp(SignUpModel Model, [FromServices] IFilesService filesService,
            [FromServices] IStorageService storageService,
            [FromServices] ISmsVerificationService verificationService)
        {
            ApiResponse apiResponse;

            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(Model.MobileNumber, "SA");

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            string email = Model.Email?.ToLower();

            FilterDefinition<Client> filter = Builders<Client>.Filter.Eq(c => c.MobileNumber, formattedMobileNumber);

            if (email != null)
            {
                filter = filter | Builders<Client>.Filter.Eq(c => c.Email, email);
            }

            Client client = await clientsRepository.GetOneAsync(filter);

            if (client != null)
            {
                string errorMessage = localizer[client.MobileNumber == formattedMobileNumber ? "errorDuplicateClientMobileNumber" : "errorDuplicateClientEmail"];

                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.DuplicateAccount,
                    Messages = new() { errorMessage }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId clientId = ObjectId.GenerateNewId();

            string profilePhotoUrl = null;

            IFormFile profilePhoto = Request.Form?.Files?.Where(file => file.Name == Parameters.ProfilePhoto).FirstOrDefault();

            if (profilePhoto != null)
            {
                string fileName = filesService.CreateFileName(clientId.ToString(), profilePhoto);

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

                profilePhotoUrl = uploadResult.url;
            }

            client = new Client()
            {
                Id = clientId,
                Name = Model.Name,
                Gender = Model.Gender,
                MobileNumber = formattedMobileNumber,
                Email = email,
                SavedAddresses = new List<SavedAddress>(),
                Wallet = 0,
                OrdersCount = 0,
                Rating = 5,
                ProfilePhoto = profilePhotoUrl,
                VerifiedMobileNumber = false,
                AccountStatus = AccountStatus.Active,
                Language = Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName,
                EnableNotifications = true,
                RegistrationDate = DateTime.UtcNow
            };

            var passwordHasher = new PasswordHasher<Client>();

            string hashedPassword = await Task.Run(() => passwordHasher.HashPassword(client, Model.Password));

            client.Password = hashedPassword;

            DatabaseOperationResult operationResult = await clientsRepository.InsertOneAsync(client);

            if (!operationResult.Result)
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

            apiResponse = await verificationService.SendClientVerificationAsync(formattedMobileNumber, Model.DeviceId);

            if (apiResponse.Error)
            {
                return new JsonResult(apiResponse);
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Messages = new() { localizer["signedUpSuccess"] }
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AllowAnonymous]
        [ModelFilter]
        public async Task<JsonResult> ResendVerificationSms([FromBody] ResendVerificationSmsModel Model,
            [FromServices] ISmsVerificationService verificationService)
        {
            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(Model.MobileNumber, "SA");

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            ApiResponse apiResponse = await verificationService.SendClientVerificationAsync(formattedMobileNumber, Model.DeviceId);

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AllowAnonymous]
        [ModelFilter]
        public async Task<JsonResult> Verify([FromBody] SmsVerificationModel Model,
            [FromServices] IRedisDatabaseRepository redis,
            [FromServices] IJwtFactory jwtFactory,
            [FromServices] EssalyService essalyService)
        {
            ApiResponse apiResponse;

            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(Model.MobileNumber, "SA");

            string mobileNumberFormatted = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            Expression<Func<Client, bool>> filter = c => c.MobileNumber == mobileNumberFormatted;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { accountCheckResult.Message }
                };

                return new JsonResult(apiResponse);
            }

            string verificationCodeKey = string.Format(CultureInfo.InvariantCulture, "client_{0}_verification_code", mobileNumberFormatted);

            string verificationCode = await redis.Database.StringGetAsync(verificationCodeKey);

            if (verificationCode != Model.VerificationCode)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectVerificationCode,
                    Messages = new() { localizer["errorIncorrectVerificationCode"] }
                };

                return new JsonResult(apiResponse);
            }

            var update = Builders<Client>.Update
                .Set(c => c.VerifiedMobileNumber, true)
                .Set(c => c.DeviceType, (DeviceType)Model.DeviceType)
                .Set(c => c.Uid, ObjectId.GenerateNewId())
                .Set(c => c.Token, Model.Token);

            DatabaseOperationResult operationResult = await clientsRepository.FindAndUpdateOneAsync(filter, update);

            client = operationResult.Data as Client;

            if (client == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            if (client.EssalyCustomerId == null)
            {
                BackgroundJob.Enqueue(() => essalyService.SendClientToEssaly(client));
            }

            await redis.Database.KeyDeleteAsync(verificationCodeKey);

            ClaimsIdentity identity = jwtFactory.GenerateClaimsIdentity(client.Id.ToString(), client.Uid.ToString(), Global.ClientRole,
                client.MobileNumber, Global.ClientsScheme);

            string sessionToken = await jwtFactory.GetClientTokenAsync(client.MobileNumber, identity);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = client,
                Values = new() { { Parameters.SessionToken, sessionToken } }
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AllowAnonymous]
        [ModelFilter]
        public async Task<JsonResult> ForgotPassword([FromBody] ForgotPasswordModel Model,
            [FromServices] ISmsVerificationService verificationService)
        {
            ApiResponse apiResponse;

            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(Model.MobileNumber, "SA");

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            Expression<Func<Client, bool>> filter = c => c.MobileNumber == formattedMobileNumber;

            Client client = await clientsRepository.GetOneAsync(filter);

            if (client == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountDoesNotExist,
                    Messages = new() { localizer["errorAccountNotFound"] }
                };

                return new JsonResult(value: apiResponse);
            }

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { accountCheckResult.Message }
                };

                return new JsonResult(apiResponse);
            }

            apiResponse = await verificationService.SendClientVerificationAsync(formattedMobileNumber, Model.DeviceId);

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AllowAnonymous]
        [ModelFilter]
        public async Task<JsonResult> ForgotPasswordVerification([FromBody] ForgotPasswordVerificationModel Model,
            [FromServices] IRedisDatabaseRepository redis, [FromServices] IJwtFactory jwtFactory)
        {
            ApiResponse apiResponse;

            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(Model.MobileNumber, "SA");

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            Expression<Func<Client, bool>> filter = c => c.MobileNumber == formattedMobileNumber;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { accountCheckResult.Message }
                };

                return new JsonResult(apiResponse);
            }

            string verificationCodeKey = string.Format(CultureInfo.InvariantCulture, "client_{0}_verification_code", formattedMobileNumber);

            string verificationCode = await redis.Database.StringGetAsync(verificationCodeKey);

            if (verificationCode != Model.VerificationCode)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectVerificationCode,
                    Messages = new() { localizer["errorIncorrectVerificationCode"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId uid = ObjectId.GenerateNewId();

            UpdateDefinition<Client> update = Builders<Client>.Update
                .Set(c => c.VerifiedMobileNumber, true)
                .Set(c => c.DeviceType, (DeviceType)Model.DeviceType)
                .Set(c => c.Token, Model.Token)
                .Set(c => c.Uid, uid);

            DatabaseOperationResult operationResult = await clientsRepository.FindAndUpdateOneAsync(filter, update);

            client = operationResult.Data as Client;

            if (client == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            ClaimsIdentity identity = jwtFactory.GenerateClaimsIdentity(client.Id.ToString(), client.Uid.ToString(), Global.ClientRole,
                client.MobileNumber, Global.ClientsScheme);

            string sessionToken = await jwtFactory.GetClientTokenAsync(client.MobileNumber, identity);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = client,
                Values = new() { { Parameters.SessionToken, sessionToken } }
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> ChangeMobileNumber([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] ChangeMobileNumerModel Model,
            [FromServices] ISmsVerificationService verificationService)
        {
            ApiResponse apiResponse;

            if (!ModelState.IsValid)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new List<string>() { localizer["errorInvalidMobileNumber"] }
                };

                return new JsonResult(apiResponse);
            }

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

            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(Model.MobileNumber, "SA");

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            Expression<Func<Client, bool>> duplicateCheckFilter = c => c.MobileNumber == formattedMobileNumber;

            bool doesExists = await clientsRepository.CountAsync(duplicateCheckFilter) > 0;

            if (doesExists)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.DuplicateAccount,
                    Messages = new() { localizer["errorDuplicateClientMobileNumber"] }
                };

                return new JsonResult(apiResponse);
            }

            apiResponse = await verificationService.SendClientVerificationAsync(formattedMobileNumber, Model.DeviceId);

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> VerifyNewMobileNumber([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] SmsVerificationModel Model,
            [FromServices] IRedisDatabaseRepository redis,
            [FromServices] EssalyService essalyService,
            [FromServices] IJwtFactory jwtFactory)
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

            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(Model.MobileNumber, "SA");

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            Expression<Func<Client, bool>> duplicateCheckFilter = c => c.MobileNumber == formattedMobileNumber;

            bool doesExists = await clientsRepository.CountAsync(duplicateCheckFilter) > 0;

            if (doesExists)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.DuplicateAccount,
                    Messages = new() { localizer["errorDuplicateClientMobileNumber"] }
                };

                return new JsonResult(apiResponse);
            }

            string verificationCodeKey = string.Format(CultureInfo.InvariantCulture, "client_{0}_verification_code", formattedMobileNumber);

            string verificationCode = await redis.Database.StringGetAsync(verificationCodeKey);

            if (verificationCode != Model.VerificationCode)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectVerificationCode,
                    Messages = new() { localizer["errorIncorrectVerificationCode"] }
                };

                return new JsonResult(apiResponse);
            }

            var update = Builders<Client>.Update
                .Set(c => c.MobileNumber, formattedMobileNumber)
                .Set(c => c.VerifiedMobileNumber, true)
                .Set(c => c.DeviceType, (DeviceType)Model.DeviceType)
                .Set(c => c.Uid, ObjectId.GenerateNewId())
                .Set(c => c.Token, Model.Token);

            DatabaseOperationResult operationResult = await clientsRepository.FindAndUpdateOneAsync(filter, update);

            client = operationResult.Data as Client;

            if (client == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            BackgroundJob.Enqueue(() => essalyService.SendClientToEssaly(client));

            await redis.Database.KeyDeleteAsync(verificationCodeKey);

            ClaimsIdentity identity = jwtFactory.GenerateClaimsIdentity(client.Id.ToString(), client.Uid.ToString(), Global.ClientRole,
                client.MobileNumber, Global.ClientsScheme);

            string sessionToken = await jwtFactory.GetClientTokenAsync(client.MobileNumber, identity);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = client,
                Values = new() { { Parameters.SessionToken, sessionToken } }
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> ChangePassword([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] ChangePasswordModel Model)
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

            PasswordHasher<Client> passwordHasher = new PasswordHasher<Client>();

            var hashedPassword = await Task.Run(() => passwordHasher.HashPassword(client, Model.Password));

            UpdateDefinition<Client> update = Builders<Client>.Update
                .Set(c => c.Password, hashedPassword);

            DatabaseOperationResult operationResult = await clientsRepository.FindAndUpdateOneAsync(filter, update);

            client = operationResult.Data as Client;

            if (client == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> SignOut([FromHeader(Name = Application.UidHeader)] string Uid)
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

            UpdateDefinition<Client> update = Builders<Client>.Update
                .Set(c => c.Uid, null)
                .Set(c => c.Token, null);

            DatabaseOperationResult operationResult = await clientsRepository.UpdateOneAsync(filter, update);

            if (operationResult.Result)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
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

        [HttpGet]
        public async Task<JsonResult> GetDeletionReasons([FromServices] IDatabaseRepository<ClientAccountDeletionReason> deletionReasonsRepository)
        {
            List<ClientAccountDeletionReason> deletionReasons = await deletionReasonsRepository.GetAllAsync();

            ApiResponse apiResponse;

            if (deletionReasons.Count > 0)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    ArrayData = deletionReasons
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountDeletionReasonNotFound,
                    Messages = new() { localizer["errorAccountDeletionNotAvailable"] }
                };
            }

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> DeleteAccount([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] AccountDeletionModel Model,
            [FromServices] IDatabaseRepository<ClientAccountDeletionReason> deletionReasonsRepository,
            [FromServices] IDatabaseRepository<Order> ordersRepository,
            [FromServices] IClientsAccountsService clientsAccountsService)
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

            PasswordHasher<Client> passwordHasher = new PasswordHasher<Client>();

            PasswordVerificationResult result = await Task.Run(() => passwordHasher.VerifyHashedPassword(client, client.Password, Model.Password));

            if (result == PasswordVerificationResult.Failed)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectCredentials,
                    Messages = new() { localizer["errorIncorrectPassword"] }
                };

                return new JsonResult(apiResponse);
            }

            if (client.Wallet < 0M)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountHasDues,
                    Messages = new() { localizer["errorAccountHasDues"] }
                };

                return new JsonResult(apiResponse);
            }

            FilterDefinition<Order> ordersFilter = Builders<Order>.Filter
                .Where(o => o.ClientId == client.Id
                    && (o.OrderStatus == OrderStatus.AcceptedByCaptain || o.OrderStatus == OrderStatus.CaptainPickedUp));

            bool hasActiveOrders = await ordersRepository.CountAsync(ordersFilter) > 0;

            if (hasActiveOrders)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OngoingOrder,
                    Messages = new() { localizer["errorAccountDeleteOngoingOrders"] }
                };

                return new JsonResult(apiResponse);
            }

            DeletionReason accountDeletionReason;

            if (Model.DeletionReasonId != null)
            {
                FilterDefinition<ClientAccountDeletionReason> deletionReasonFilter = Builders<ClientAccountDeletionReason>.Filter.Eq(ca => ca.Id, new ObjectId(Model.DeletionReasonId));

                ClientAccountDeletionReason deletionReason = await deletionReasonsRepository.GetOneAsync(deletionReasonFilter);

                if (deletionReason == null)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.AccountDeletionReasonNotFound,
                        Messages = new() { localizer["errorInvalidDeletionReason"] }
                    };

                    return new JsonResult(apiResponse);
                }

                accountDeletionReason = new DeletionReason()
                {
                    Id = ObjectId.GenerateNewId(),
                    DeletionReasonCategory = deletionReason.Id,
                    ArabicName = deletionReason.ArabicName,
                    EnglishName = deletionReason.EnglishName,
                    OtherDeletionReason = null
                };
            }
            else
            {
                accountDeletionReason = new DeletionReason()
                {
                    Id = ObjectId.GenerateNewId(),
                    DeletionReasonCategory = null,
                    ArabicName = null,
                    EnglishName = null,
                    OtherDeletionReason = Model.OtherDeletionReason
                };
            }

            DatabaseOperationResult operationResult = await clientsAccountsService.DeleteAccountAsync(client, accountDeletionReason);

            if (operationResult.Result)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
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

namespace HumHum.Backend.Areas.Clients.Controllers.V2
{
    [Area("Clients")]
    [ApiVersion(2.0)]
    [Authorize(AuthenticationSchemes = Global.ClientsScheme, Policy = Global.ClientPolicy, Roles = Global.ClientRole)]
    public class AccountController : Controller
    {
        private readonly IDatabaseRepository<Client> clientsRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public AccountController(IDatabaseRepository<Client> clientsRepository, IAccountService accountService,
            IStringLocalizer<SharedResource> localizer)
        {
            this.clientsRepository = clientsRepository;
            this.accountService = accountService;
            this.localizer = localizer;
        }

        [HttpPost]
        [AllowAnonymous]
        [ModelFilter]
        public async Task<JsonResult> LogIn([FromBody] OtpLoginModel Model,
            [FromServices] ISmsVerificationService verificationService)
        {
            ApiResponse apiResponse;

            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(Model.MobileNumber, "SA");

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            Expression<Func<Client, bool>> filter = c => c.MobileNumber == formattedMobileNumber;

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

            apiResponse = await verificationService.SendClientVerificationAsync(formattedMobileNumber, Model.DeviceId);

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AllowAnonymous]
        [JsonModelFilter(typeof(OtpSignUpModel), false, new string[] { })]
        public async Task<JsonResult> SignUp(OtpSignUpModel Model, [FromServices] IFilesService filesService,
            [FromServices] IStorageService storageService,
            [FromServices] ISmsVerificationService verificationService)
        {
            ApiResponse apiResponse;

            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(Model.MobileNumber, "SA");

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            string email = Model.Email?.ToLower();

            FilterDefinition<Client> filter = Builders<Client>.Filter.Eq(c => c.MobileNumber, formattedMobileNumber);

            if (email != null)
            {
                filter = filter | Builders<Client>.Filter.Eq(c => c.Email, email);
            }

            Client client = await clientsRepository.GetOneAsync(filter);

            if (client != null)
            {
                string errorMessage = localizer[client.MobileNumber == formattedMobileNumber ? "errorDuplicateClientMobileNumber" : "errorDuplicateClientEmail"];

                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.DuplicateAccount,
                    Messages = new() { errorMessage }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId clientId = ObjectId.GenerateNewId();

            string profilePhotoUrl = null;

            IFormFile profilePhoto = Request.Form?.Files?.Where(file => file.Name == Parameters.ProfilePhoto).FirstOrDefault();

            if (profilePhoto != null)
            {
                string fileName = filesService.CreateFileName(clientId.ToString(), profilePhoto);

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

                profilePhotoUrl = uploadResult.url;
            }

            client = new Client()
            {
                Id = clientId,
                Name = Model.Name,
                Gender = Model.Gender ?? Gender.Male,
                MobileNumber = formattedMobileNumber,
                Email = email,
                SavedAddresses = new List<SavedAddress>(),
                Wallet = 0,
                OrdersCount = 0,
                Rating = 5,
                ProfilePhoto = profilePhotoUrl,
                VerifiedMobileNumber = false,
                AccountStatus = AccountStatus.Active,
                Language = Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName,
                EnableNotifications = true,
                RegistrationDate = DateTime.UtcNow
            };

            DatabaseOperationResult operationResult = await clientsRepository.InsertOneAsync(client);

            if (!operationResult.Result)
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

            apiResponse = await verificationService.SendClientVerificationAsync(formattedMobileNumber, Model.DeviceId);

            if (apiResponse.Error)
            {
                return new JsonResult(apiResponse);
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Messages = new() { localizer["signedUpSuccess"] }
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> DeleteAccount([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] OtpAccountDeletionModel Model,
            [FromServices] IDatabaseRepository<ClientAccountDeletionReason> deletionReasonsRepository,
            [FromServices] IDatabaseRepository<Order> ordersRepository,
            [FromServices] ISmsVerificationService verificationService)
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

            if (client.Wallet < 0M)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountHasDues,
                    Messages = new() { localizer["errorAccountHasDues"] }
                };

                return new JsonResult(apiResponse);
            }

            FilterDefinition<Order> ordersFilter = Builders<Order>.Filter
                .Where(o => o.ClientId == client.Id
                    && (o.OrderStatus == OrderStatus.AcceptedByCaptain || o.OrderStatus == OrderStatus.CaptainPickedUp));

            bool hasActiveOrders = await ordersRepository.CountAsync(ordersFilter) > 0;

            if (hasActiveOrders)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OngoingOrder,
                    Messages = new() { localizer["errorAccountDeleteOngoingOrders"] }
                };

                return new JsonResult(apiResponse);
            }

            if (Model.DeletionReasonId != null)
            {
                FilterDefinition<ClientAccountDeletionReason> deletionReasonFilter = Builders<ClientAccountDeletionReason>.Filter.Eq(ca => ca.Id, new ObjectId(Model.DeletionReasonId));

                ClientAccountDeletionReason deletionReason = await deletionReasonsRepository.GetOneAsync(deletionReasonFilter);

                if (deletionReason == null)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.AccountDeletionReasonNotFound,
                        Messages = new() { localizer["errorInvalidDeletionReason"] }
                    };

                    return new JsonResult(apiResponse);
                }
            }

            apiResponse = await verificationService.SendClientVerificationAsync(client.MobileNumber, Model.DeviceId);

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> DeleteAccountVerification([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] ConfirmAccountDeletionModel Model,
            [FromServices] IDatabaseRepository<ClientAccountDeletionReason> deletionReasonsRepository,
            [FromServices] IDatabaseRepository<Order> ordersRepository,
            [FromServices] IClientsAccountsService clientsAccountsService,
            [FromServices] IRedisDatabaseRepository redis)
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

            string verificationCodeKey = string.Format(CultureInfo.InvariantCulture, "client_{0}_verification_code", client.MobileNumber);

            string verificationCode = await redis.Database.StringGetAsync(verificationCodeKey);

            if (verificationCode != Model.VerificationCode)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectVerificationCode,
                    Messages = new() { localizer["errorIncorrectVerificationCode"] }
                };

                return new JsonResult(apiResponse);
            }

            if (client.Wallet < 0M)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountHasDues,
                    Messages = new() { localizer["errorAccountHasDues"] }
                };

                return new JsonResult(apiResponse);
            }

            FilterDefinition<Order> ordersFilter = Builders<Order>.Filter
                .Where(o => o.ClientId == client.Id
                    && (o.OrderStatus == OrderStatus.AcceptedByCaptain || o.OrderStatus == OrderStatus.CaptainPickedUp));

            bool hasActiveOrders = await ordersRepository.CountAsync(ordersFilter) > 0;

            if (hasActiveOrders)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OngoingOrder,
                    Messages = new() { localizer["errorAccountDeleteOngoingOrders"] }
                };

                return new JsonResult(apiResponse);
            }

            DeletionReason accountDeletionReason;

            if (Model.DeletionReasonId != null)
            {
                FilterDefinition<ClientAccountDeletionReason> deletionReasonFilter = Builders<ClientAccountDeletionReason>.Filter.Eq(ca => ca.Id, new ObjectId(Model.DeletionReasonId));

                ClientAccountDeletionReason deletionReason = await deletionReasonsRepository.GetOneAsync(deletionReasonFilter);

                if (deletionReason == null)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.AccountDeletionReasonNotFound,
                        Messages = new() { localizer["errorInvalidDeletionReason"] }
                    };

                    return new JsonResult(apiResponse);
                }

                accountDeletionReason = new DeletionReason()
                {
                    Id = ObjectId.GenerateNewId(),
                    DeletionReasonCategory = deletionReason.Id,
                    ArabicName = deletionReason.ArabicName,
                    EnglishName = deletionReason.EnglishName,
                    OtherDeletionReason = null
                };
            }
            else
            {
                accountDeletionReason = new DeletionReason()
                {
                    Id = ObjectId.GenerateNewId(),
                    DeletionReasonCategory = null,
                    ArabicName = null,
                    EnglishName = null,
                    OtherDeletionReason = Model.OtherDeletionReason
                };
            }

            DatabaseOperationResult operationResult = await clientsAccountsService.DeleteAccountAsync(client, accountDeletionReason);

            if (operationResult.Result)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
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
