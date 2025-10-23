using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Account;
using HumHum.Backend.ApiModels.Captains;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Admins;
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

namespace HumHum.Backend.Areas.Captains.Controllers
{
    [Area("Captains")]
    [Authorize(AuthenticationSchemes = Global.CaptainsScheme, Policy = Global.CaptainPolicy, Roles = Global.CaptainRole)]
    public class AccountController : Controller
    {
        private readonly IDatabaseRepository<Captain> captainsRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public AccountController(IDatabaseRepository<Captain> captainsRepository, IAccountService accountService,
            IStringLocalizer<SharedResource> localizer)
        {
            this.captainsRepository = captainsRepository;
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

            FilterDefinition<Captain> filter = Builders<Captain>.Filter.Eq(c => c.MobileNumber, formattedMobileNumber);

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

            PasswordHasher<Captain> passwordHasher = new PasswordHasher<Captain>();

            PasswordVerificationResult result = await Task.Run(() => passwordHasher.VerifyHashedPassword(captain, captain.Password, Model.Password));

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

            if (!captain.VerifiedMobileNumber)
            {
                apiResponse = await verificationService.SendCaptainVerificationAsync(formattedMobileNumber, Model.DeviceId);

                if (!apiResponse.Error)
                {
                    apiResponse.Error = true;
                    apiResponse.Code = ApiCodes.UnVerifiedMobileNumber;
                }

                return new JsonResult(apiResponse);
            }

            ObjectId uid = ObjectId.GenerateNewId();

            UpdateDefinition<Captain> update = Builders<Captain>.Update
                .Set(c => c.DeviceType, (DeviceType)Model.DeviceType)
                .Set(c => c.Token, Model.Token)
                .Set(c => c.Uid, uid)
                .Set(c => c.Language, Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName);

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                string newHashedPassword = await Task.Run(() => passwordHasher.HashPassword(captain, Model.Password));

                update = update.Set(c => c.Password, newHashedPassword);
            }

            DatabaseOperationResult operationResult = await captainsRepository.FindAndUpdateOneAsync(filter, update);

            captain = operationResult.Data as Captain;

            if (captain == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            ClaimsIdentity identity = jwtFactory.GenerateClaimsIdentity(captain.Id.ToString(), captain.Uid.ToString(), Global.CaptainRole,
                captain.MobileNumber, Global.CaptainsScheme);

            string sessionToken = await jwtFactory.GetCaptainTokenAsync(captain.MobileNumber, identity);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = captain,
                Values = new() { { Parameters.SessionToken, sessionToken } }
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AllowAnonymous]
        [JsonModelFilter(typeof(CaptainSignUpModel), true, new string[] { Parameters.ProfilePhoto })]
        public async Task<JsonResult> SignUp(CaptainSignUpModel Model, [FromServices] IRedisStorageRepository settingsRepository,
            [FromServices] IFilesService filesService, [FromServices] IStorageService storageService,
            [FromServices] IDatabaseRepository<CaptainDocumentCategory> documentsCategoriesRepository,
            [FromServices] IDatabaseRepository<VehicleBrand> vehiclesBrandsRepository,
            [FromServices] ISmsVerificationService verificationService)
        {
            ApiResponse apiResponse;

            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(Model.MobileNumber, "SA");

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            string email = Model.Email?.ToLower();

            List<FilterDefinition<Captain>> filters = new List<FilterDefinition<Captain>>
            {
                Builders<Captain>.Filter.Eq(c => c.MobileNumber, formattedMobileNumber),
                Builders<Captain>.Filter.Eq(c => c.IdNumber, Model.IdNumber)
            };

            if (email != null)
            {
                filters.Add(Builders<Captain>.Filter.Eq(c => c.Email, email));
            }

            FilterDefinition<Captain> filter = Builders<Captain>.Filter.Or(filters);

            Captain captain = await captainsRepository.GetOneAsync(filter);

            if (captain != null)
            {
                string errorMessage = captain switch
                {
                    _ when captain.MobileNumber == formattedMobileNumber => "errorDuplicateCaptainMobileNumber",
                    _ when captain.IdNumber == Model.IdNumber => "errorDuplicateCaptainIdNumber",
                    _ when captain.Email == Model.Email && !string.IsNullOrWhiteSpace(Model.Email) => "errorDuplicateCaptainEmail",
                    _ => "errorGeneral"
                };

                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.DuplicateAccount,
                    Messages = new() { localizer[errorMessage] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId? vehicleBrandId = string.IsNullOrWhiteSpace(Model.VehicleBrandId) ? null : new ObjectId(Model.VehicleBrandId);

            ObjectId? vehicleModelId = string.IsNullOrWhiteSpace(Model.VehicleModelId) ? null : new ObjectId(Model.VehicleModelId);

            VehicleBrandData vehicleBrandData = new VehicleBrandData()
            {
                BrandId = vehicleBrandId,
                ModelId = vehicleModelId
            };

            if (vehicleBrandId != null)
            {
                FilterDefinition<VehicleBrand> vehicleBrandFilter = Builders<VehicleBrand>.Filter.Eq(vb => vb.Id, vehicleBrandId.Value);

                VehicleBrand vehicleBrand = await vehiclesBrandsRepository.GetOneAsync(vehicleBrandFilter);

                if (vehicleBrand == null)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.VehicleBrandNotFound,
                        Messages = new() { localizer["errorVehicleBrandNotFound"] }
                    };

                    return new JsonResult(apiResponse);
                }

                vehicleBrandData.BrandName = vehicleBrand.Name;

                if (vehicleModelId != null)
                {
                    VehicleModel vehicleModel = vehicleBrand.Models.FirstOrDefault(vm => vm.Id == vehicleModelId);

                    if (vehicleModel == null)
                    {
                        apiResponse = new ApiResponse()
                        {
                            Error = true,
                            Code = ApiCodes.VehicleModelNotFound,
                            Messages = new() { localizer["errorVehicleModelNotFound"] }
                        };

                        return new JsonResult(apiResponse);
                    }

                    vehicleBrandData.ModelName = vehicleModel.Name;
                }
                else
                {
                    vehicleBrandData.ModelName = Model.OtherVehicleModelName;
                }
            }
            else
            {
                vehicleBrandData.BrandName = Model.OtherVehicleBrandName;
            }

            List<IFormFile> files = Request.Form.Files?
                .Where(file => file.Name != Parameters.ProfilePhoto)?.ToList() ?? new();

            List<CaptainDocumentCategory> documentsCategories = await documentsCategoriesRepository.GetAllAsync();

            bool isComplete = documentsCategories.All(category => files.Any(file => file.Name == category.Id.ToString()));

            if (!isComplete)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncompleteCaptainDocuments,
                    Messages = new() { localizer["errorCaptainDocuments"] }
                };

                return new JsonResult(apiResponse);
            }

            List<CaptainDocument> captainDocuments = new List<CaptainDocument>();

            ObjectId captainId = ObjectId.GenerateNewId();

            foreach (CaptainDocumentCategory category in documentsCategories)
            {
                IFormFile file = files.FirstOrDefault(file => file.Name == category.Id.ToString());

                if (file == null)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.IncompleteCaptainDocuments,
                        Messages = new() { localizer["errorCaptainDocuments"] }
                    };

                    return new JsonResult(apiResponse);
                }

                string id = string.Format(CultureInfo.InvariantCulture, "{0}_{1}", category.Id.ToString(), captainId);
                string documentFileName = filesService.CreateFileName(id, file: file);

                (bool result, string url) documentUploadResult = await storageService.StoreFileAsync(storageService
                    .GetConfiguration().CaptainsDocumentsContainer, documentFileName, file);

                if (!documentUploadResult.result)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.UploadError,
                        Messages = new() { localizer["errorUploadCaptainDocuments"] }
                    };

                    return new JsonResult(apiResponse);
                }

                CaptainDocument driverDocument = new CaptainDocument()
                {
                    Id = ObjectId.GenerateNewId(),
                    CategoryId = category.Id,
                    DocumentFileName = documentFileName,
                    DocumentFileUrl = documentUploadResult.url
                };

                captainDocuments.Add(item: driverDocument);
            }

            IFormFile profilePhoto = Request.Form?.Files.Where(file => file.Name == Parameters.ProfilePhoto).FirstOrDefault();

            string fileName = filesService.CreateFileName(captainId.ToString(), profilePhoto);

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

            bool automaticallyActivateCaptain = (bool)await settingsRepository
                .GetRedisValueAsync(nameof(SettingsViewModel.AutomaticCaptainsApproval), false);

            ObjectId cityId = new ObjectId(Model.CityId);

            if (Model.Birthdate != null)
            {
                DateTime.SpecifyKind(Model.Birthdate.Value, DateTimeKind.Utc);
            }

            captain = new Captain()
            {
                Id = captainId,
                CityId = cityId,
                CurrentOrders = new List<ObjectId>(),
                Name = Model.Name,
                Gender = Model.Gender,
                MobileNumber = formattedMobileNumber,
                Email = email,
                Birthdate = Model.Birthdate,
                Wallet = 0,
                OrdersCount = 0,
                Rating = 5,
                Availability = automaticallyActivateCaptain,
                ProfilePhoto = uploadResult.url,
                VerifiedMobileNumber = false,
                IdNumber = Model.IdNumber,
                VehicleNumber = Model.VehicleNumber,
                LicensePlateLetters = Model.VehicleNumber.Substring(5),
                LicensePlateNumbers = Model.VehicleNumber.Substring(0, 4),
                VehicleBrandData = vehicleBrandData,
                SequenceNumber = Model.SequenceNumber,
                AccountStatus = automaticallyActivateCaptain ? AccountStatus.Active : AccountStatus.Pending,
                Documents = captainDocuments,
                Token = Model.Token,
                Language = Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName,
                EnableNotifications = true,
                RegistrationDate = DateTime.UtcNow
            };

            var passwordHasher = new PasswordHasher<Captain>();

            string hashedPassword = await Task.Run(() => passwordHasher.HashPassword(captain, Model.Password));

            captain.Password = hashedPassword;

            DatabaseOperationResult operationResult = await captainsRepository.InsertOneAsync(captain);

            if (!operationResult.Result)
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

            apiResponse = await verificationService.SendCaptainVerificationAsync(formattedMobileNumber, Model.DeviceId);

            if (apiResponse.Error)
            {
                return new JsonResult(apiResponse);
            }

            if (automaticallyActivateCaptain)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Messages = new() { localizer["signedUpSuccess"] }
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.AccountIsPending,
                    Messages = new() { localizer["signedUpSuccessPending"] }
                };
            }

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AllowAnonymous]
        [ModelFilter]
        public async Task<JsonResult> ResendVerificationSms([FromBody] ResendVerificationSmsModel Model, [FromServices] ISmsVerificationService verificationService)
        {
            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(Model.MobileNumber, "SA");

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            ApiResponse apiResponse = await verificationService.SendCaptainVerificationAsync(formattedMobileNumber, Model.DeviceId);

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AllowAnonymous]
        [ModelFilter]
        public async Task<JsonResult> Verify([FromBody] SmsVerificationModel Model,
            [FromServices] IRedisDatabaseRepository redis, [FromServices] IJwtFactory jwtFactory)
        {
            ApiResponse apiResponse;

            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(Model.MobileNumber, "SA");

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            Expression<Func<Captain, bool>> filter = c => c.MobileNumber == formattedMobileNumber;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain, allowPendingAccount: true);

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

            string verificationCodeKey = string.Format(CultureInfo.InvariantCulture, "captain_{0}_verification_code", formattedMobileNumber);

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

            var update = Builders<Captain>.Update
                .Set(c => c.VerifiedMobileNumber, true)
                .Set(c => c.DeviceType, (DeviceType)Model.DeviceType)
                .Set(c => c.Token, Model.Token)
                .Set(c => c.Uid, ObjectId.GenerateNewId());

            DatabaseOperationResult operationResult = await captainsRepository.FindAndUpdateOneAsync(filter, update);

            captain = operationResult.Data as Captain;

            if (captain == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            await redis.Database.KeyDeleteAsync(verificationCodeKey);

            ClaimsIdentity identity = jwtFactory.GenerateClaimsIdentity(captain.Id.ToString(), captain.Uid.ToString(), Global.CaptainRole,
                captain.MobileNumber, Global.CaptainsScheme);

            string sessionToken = await jwtFactory.GetCaptainTokenAsync(captain.MobileNumber, identity);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = captain,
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

            Expression<Func<Captain, bool>> filter = c => c.MobileNumber == formattedMobileNumber;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            if (captain == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountDoesNotExist,
                    Messages = new() { localizer["errorAccountNotFound"] }
                };

                return new JsonResult(value: apiResponse);
            }

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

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

            apiResponse = await verificationService.SendCaptainVerificationAsync(formattedMobileNumber, Model.DeviceId);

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

            Expression<Func<Captain, bool>> filter = c => c.MobileNumber == formattedMobileNumber;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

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

            string verificationCodeKey = string.Format(CultureInfo.InvariantCulture, "captain_{0}_verification_code", formattedMobileNumber);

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

            UpdateDefinition<Captain> update = Builders<Captain>.Update
                .Set(c => c.VerifiedMobileNumber, true)
                .Set(c => c.DeviceType, (DeviceType)Model.DeviceType)
                .Set(c => c.Token, Model.Token)
                .Set(c => c.Uid, uid);

            DatabaseOperationResult operationResult = await captainsRepository.FindAndUpdateOneAsync(filter, update);

            captain = operationResult.Data as Captain;

            if (captain == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            ClaimsIdentity identity = jwtFactory.GenerateClaimsIdentity(captain.Id.ToString(), captain.Uid.ToString(), Global.CaptainRole,
                captain.MobileNumber, Global.CaptainsScheme);

            string sessionToken = await jwtFactory.GetCaptainTokenAsync(captain.MobileNumber, identity);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = captain,
                Values = new() { { Parameters.SessionToken, sessionToken } }
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> ChangeMobileNumber([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] ChangeMobileNumerModel Model, [FromServices] ISmsVerificationService verificationService)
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

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            Expression<Func<Captain, bool>> duplicateCheckFilter = c => c.MobileNumber == formattedMobileNumber;

            bool doesExists = await captainsRepository.CountAsync(duplicateCheckFilter) > 0;

            if (doesExists)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.DuplicateAccount,
                    Messages = new() { localizer["errorDuplicateCaptainMobileNumber"] }
                };

                return new JsonResult(apiResponse);
            }

            apiResponse = await verificationService.SendCaptainVerificationAsync(formattedMobileNumber, Model.DeviceId);

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> VerifyNewMobileNumber([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] SmsVerificationModel Model, [FromServices] IRedisDatabaseRepository redis,
            [FromServices] IJwtFactory jwtFactory)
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

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            Expression<Func<Captain, bool>> duplicateCheckFilter = c => c.MobileNumber == formattedMobileNumber;

            bool doesExists = await captainsRepository.CountAsync(duplicateCheckFilter) > 0;

            if (doesExists)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.DuplicateAccount,
                    Messages = new() { localizer["errorDuplicateCaptainMobileNumber"] }
                };

                return new JsonResult(apiResponse);
            }

            string verificationCodeKey = string.Format(CultureInfo.InvariantCulture, "captain_{0}_verification_code", formattedMobileNumber);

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

            var update = Builders<Captain>.Update
                .Set(c => c.MobileNumber, formattedMobileNumber)
                .Set(c => c.VerifiedMobileNumber, true)
                .Set(c => c.DeviceType, (DeviceType)Model.DeviceType)
                .Set(c => c.Token, Model.Token)
                .Set(c => c.Uid, ObjectId.GenerateNewId());

            DatabaseOperationResult operationResult = await captainsRepository.FindAndUpdateOneAsync(filter, update);

            captain = operationResult.Data as Captain;

            if (captain == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            await redis.Database.KeyDeleteAsync(verificationCodeKey);

            ClaimsIdentity identity = jwtFactory.GenerateClaimsIdentity(captain.Id.ToString(), captain.Uid.ToString(), Global.CaptainRole,
                captain.MobileNumber, Global.CaptainsScheme);

            string sessionToken = await jwtFactory.GetCaptainTokenAsync(captain.MobileNumber, identity);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = captain,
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

            PasswordHasher<Captain> passwordHasher = new PasswordHasher<Captain>();

            /*            PasswordVerificationResult result = await Task.Run(() => passwordHasher
                            .VerifyHashedPassword(captain, captain.Password, Model.OldPassword));

                        if (result == PasswordVerificationResult.Failed)
                        {
                            apiResponse = new ApiResponse()
                            {
                                Error = true,
                                Code = ApiCodes.IncorrectCredentials,
                                Messages = new() { localizer["errorIncorrectPassword"] }
                            };

                            return new JsonResult(apiResponse);
                        }*/

            var hashedPassword = await Task.Run(() => passwordHasher.HashPassword(captain, Model.Password));

            UpdateDefinition<Captain> update = Builders<Captain>.Update
                .Set(c => c.Password, hashedPassword);

            DatabaseOperationResult operationResult = await captainsRepository.FindAndUpdateOneAsync(filter, update);

            captain = operationResult.Data as Captain;

            if (captain == null)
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

            UpdateDefinition<Captain> update = Builders<Captain>.Update
                .Set(c => c.Uid, null)
                .Set(c => c.Token, null)
                .Set(c => c.Availability, false);

            DatabaseOperationResult operationResult = await captainsRepository.UpdateOneAsync(filter, update);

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
        public async Task<JsonResult> GetDeletionReasons([FromServices] IDatabaseRepository<CaptainAccountDeletionReason> deletionReasonsRepository)
        {
            List<CaptainAccountDeletionReason> deletionReasons = await deletionReasonsRepository.GetAllAsync();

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
            [FromServices] IDatabaseRepository<CaptainAccountDeletionReason> deletionReasonsRepository,
            [FromServices] IDatabaseRepository<Order> ordersRepository,
            [FromServices] ICaptainsAccountsService captainsAccountsService)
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

            PasswordHasher<Captain> passwordHasher = new PasswordHasher<Captain>();

            PasswordVerificationResult result = await Task.Run(() => passwordHasher.VerifyHashedPassword(captain, captain.Password, Model.Password));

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

            if (captain.Wallet < 0M)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountHasDues,
                    Messages = new() { localizer["errorAccountHasDues"] }
                };

                return new JsonResult(apiResponse);
            }
            else if (captain.Wallet > 0M)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountHasWalletCredit,
                    Messages = new() { localizer["errorAccountHasWalletCredit"] }
                };

                return new JsonResult(apiResponse);
            }

            FilterDefinition<Order> ordersFilter = Builders<Order>.Filter
                .Where(o => o.CaptainId == captain.Id
                    && (o.OrderStatus == OrderStatus.AcceptedByCaptain || o.OrderStatus == OrderStatus.CaptainPickedUp));

            bool hasActiveOrders = await ordersRepository.CountAsync(ordersFilter) > 0;

            if (hasActiveOrders || captain.CurrentOrders?.Count > 0)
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
                FilterDefinition<CaptainAccountDeletionReason> deletionReasonFilter = Builders<CaptainAccountDeletionReason>.Filter.Eq(ca => ca.Id, new ObjectId(Model.DeletionReasonId));

                CaptainAccountDeletionReason deletionReason = await deletionReasonsRepository.GetOneAsync(deletionReasonFilter);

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

            DatabaseOperationResult operationResult = await captainsAccountsService.DeleteAccountAsync(captain, accountDeletionReason);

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
