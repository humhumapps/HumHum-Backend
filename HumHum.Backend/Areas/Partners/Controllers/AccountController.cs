using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Account;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Partners;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using PhoneNumbers;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Partners.Controllers
{
    [Area("Partners")]
    [Authorize(AuthenticationSchemes = Global.PartnersEmployeesScheme, Policy = Global.PartnerEmployeePolicy, Roles = Global.PartnerEmployeeRole)]
    public class AccountController : Controller
    {
        private readonly IDatabaseRepository<Employee> employeesRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public AccountController(IDatabaseRepository<Employee> employeesRepository, IAccountService accountService,
            IStringLocalizer<SharedResource> localizer)
        {
            this.employeesRepository = employeesRepository;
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

            Expression<Func<Employee, bool>> filter = e => e.MobileNumber == formattedMobileNumber;

            LookupStageDefinition<Employee> lookupStage = new LookupStageDefinition<Employee>()
            {
                InnerCollectionName = DatabaseDocumentUtils.GetCollectionName<Branch>(),
                OuterKey = new ExpressionFieldDefinition<Employee, ObjectId>(e => e.Id).RenderField(),
                InnerKey = new ExpressionFieldDefinition<Branch, ObjectId?>(b => b.EmployeeId).RenderField(),
                ResultField = new ExpressionFieldDefinition<EmployeeWithBranch, Branch>(e => e.Branch).RenderField()
            };

            EmployeeWithBranch employeeWithBranch = await employeesRepository.GetOneJoinedAsync<EmployeeWithBranch>(lookupStage, null, filter, null);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employeeWithBranch);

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

            PasswordHasher<Employee> passwordHasher = new PasswordHasher<Employee>();

            PasswordVerificationResult result = await Task.Run(() => passwordHasher.VerifyHashedPassword(employeeWithBranch, employeeWithBranch.Password, Model.Password));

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

            if (!employeeWithBranch.VerifiedMobileNumber)
            {
                apiResponse = await verificationService.SendEmployeeVerificationAsync(formattedMobileNumber, Model.DeviceId);

                if (!apiResponse.Error)
                {
                    apiResponse.Error = true;
                    apiResponse.Code = ApiCodes.UnVerifiedMobileNumber;
                }

                return new JsonResult(apiResponse);
            }

            if (employeeWithBranch.Branch == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.BranchNotFound,
                    Messages = new() { localizer["errorEmployeeBranchNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId uid = ObjectId.GenerateNewId();

            UpdateDefinition<Employee> update = Builders<Employee>.Update
                .Set(e => e.DeviceType, (DeviceType)Model.DeviceType)
                .Set(e => e.Token, Model.Token)
                .Set(e => e.Uid, uid)
                .Set(e => e.Language, Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName);

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                string newHashedPassword = await Task.Run(() => passwordHasher.HashPassword(employeeWithBranch, Model.Password));

                update = update.Set(e => e.Password, newHashedPassword);
            }

            DatabaseOperationResult operationResult = await employeesRepository.FindAndUpdateOneAsync(filter, update);

            Employee employee = operationResult.Data as Employee;

            if (employee == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            ClaimsIdentity identity = jwtFactory.GenerateClaimsIdentity(employee.Id.ToString(), employee.Uid.ToString(), Global.PartnerEmployeeRole,
                employee.MobileNumber, Global.PartnersEmployeesScheme);

            string sessionToken = await jwtFactory.GetEmployeeTokenAsync(employee.MobileNumber, identity);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = employee,
                Values = new() {
                    { Parameters.SessionToken, sessionToken },
                    { Parameters.Availability, employeeWithBranch.Branch.IsAvailable }
                }
            };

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

            string mobileNumberFormatted = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            Expression<Func<Employee, bool>> filter = e => e.MobileNumber == mobileNumberFormatted;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee);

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

            string verificationCodeKey = string.Format(CultureInfo.InvariantCulture, "employee_{0}_verification_code", mobileNumberFormatted);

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

            var update = Builders<Employee>.Update
                .Set(e => e.VerifiedMobileNumber, true)
                .Set(e => e.DeviceType, (DeviceType)Model.DeviceType)
                .Set(e => e.Uid, ObjectId.GenerateNewId())
                .Set(e => e.Token, Model.Token);

            DatabaseOperationResult operationResult = await employeesRepository.FindAndUpdateOneAsync(filter, update);

            employee = operationResult.Data as Employee;

            if (employee == null)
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

            ClaimsIdentity identity = jwtFactory.GenerateClaimsIdentity(employee.Id.ToString(), employee.Uid.ToString(), Global.PartnerEmployeeRole,
                employee.MobileNumber, Global.PartnersEmployeesScheme);

            string sessionToken = await jwtFactory.GetEmployeeTokenAsync(employee.MobileNumber, identity);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = employee,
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

            Expression<Func<Employee, bool>> filter = e => e.MobileNumber == formattedMobileNumber;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            if (employee == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountDoesNotExist,
                    Messages = new() { localizer["errorAccountNotFound"] }
                };

                return new JsonResult(value: apiResponse);
            }

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee);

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

            apiResponse = await verificationService.SendEmployeeVerificationAsync(formattedMobileNumber, Model.DeviceId);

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

            Expression<Func<Employee, bool>> filter = e => e.MobileNumber == formattedMobileNumber;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee);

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

            string verificationCodeKey = string.Format(CultureInfo.InvariantCulture, "employee_{0}_verification_code", formattedMobileNumber);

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

            UpdateDefinition<Employee> update = Builders<Employee>.Update
                .Set(e => e.VerifiedMobileNumber, true)
                .Set(e => e.DeviceType, (DeviceType)Model.DeviceType)
                .Set(e => e.Token, Model.Token)
                .Set(e => e.Uid, uid);

            DatabaseOperationResult operationResult = await employeesRepository.FindAndUpdateOneAsync(filter, update);

            employee = operationResult.Data as Employee;

            if (employee == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };

                return new JsonResult(apiResponse);
            }

            ClaimsIdentity identity = jwtFactory.GenerateClaimsIdentity(employee.Id.ToString(), employee.Uid.ToString(), Global.PartnerEmployeeRole,
                employee.MobileNumber, Global.PartnersEmployeesScheme);

            string sessionToken = await jwtFactory.GetEmployeeTokenAsync(employee.MobileNumber, identity);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = employee,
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

            Expression<Func<Employee, bool>> filter = e => e.Uid == uid;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee);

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

            Expression<Func<Employee, bool>> duplicateCheckFilter = e => e.MobileNumber == formattedMobileNumber;

            bool doesExists = await employeesRepository.CountAsync(duplicateCheckFilter) > 0;

            if (doesExists)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.DuplicateAccount,
                    Messages = new() { localizer["errorDuplicateEmployeeMobileNumber"] }
                };

                return new JsonResult(apiResponse);
            }

            apiResponse = await verificationService.SendEmployeeVerificationAsync(formattedMobileNumber, Model.DeviceId);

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

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Employee, bool>> filter = e => e.Uid == uid;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee);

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

            Expression<Func<Employee, bool>> duplicateCheckFilter = e => e.MobileNumber == formattedMobileNumber;

            bool doesExists = await employeesRepository.CountAsync(duplicateCheckFilter) > 0;

            if (doesExists)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.DuplicateAccount,
                    Messages = new() { localizer["errorDuplicateEmployeeMobileNumber"] }
                };

                return new JsonResult(apiResponse);
            }

            string verificationCodeKey = string.Format(CultureInfo.InvariantCulture, "employee_{0}_verification_code", formattedMobileNumber);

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

            var update = Builders<Employee>.Update
                .Set(e => e.MobileNumber, formattedMobileNumber)
                .Set(e => e.VerifiedMobileNumber, true)
                .Set(e => e.DeviceType, (DeviceType)Model.DeviceType)
                .Set(e => e.Uid, ObjectId.GenerateNewId())
                .Set(e => e.Token, Model.Token);

            DatabaseOperationResult operationResult = await employeesRepository.FindAndUpdateOneAsync(filter, update);

            employee = operationResult.Data as Employee;

            if (employee == null)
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

            ClaimsIdentity identity = jwtFactory.GenerateClaimsIdentity(employee.Id.ToString(), employee.Uid.ToString(), Global.PartnerEmployeeRole,
                employee.MobileNumber, Global.PartnersEmployeesScheme);

            string sessionToken = await jwtFactory.GetEmployeeTokenAsync(employee.MobileNumber, identity);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = employee,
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

            Expression<Func<Employee, bool>> filter = e => e.Uid == uid;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee);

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

            PasswordHasher<Employee> passwordHasher = new PasswordHasher<Employee>();

            var hashedPassword = await Task.Run(() => passwordHasher.HashPassword(employee, Model.Password));

            UpdateDefinition<Employee> update = Builders<Employee>.Update
                .Set(e => e.Password, hashedPassword);

            DatabaseOperationResult operationResult = await employeesRepository.FindAndUpdateOneAsync(filter, update);

            employee = operationResult.Data as Employee;

            if (employee == null)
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

            Expression<Func<Employee, bool>> filter = e => e.Uid == uid;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee);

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

            UpdateDefinition<Employee> update = Builders<Employee>.Update
                .Set(e => e.Uid, null)
                .Set(e => e.Token, null);

            DatabaseOperationResult operationResult = await employeesRepository.UpdateOneAsync(filter, update);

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
