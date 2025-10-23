using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Employees;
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

namespace HumHum.Backend.Areas.Partners.Controllers
{
    [Area("Partners")]
    [Authorize(AuthenticationSchemes = Global.PartnersEmployeesScheme, Policy = Global.PartnerEmployeePolicy, Roles = Global.PartnerEmployeeRole)]
    public class ProfileController : Controller
    {
        private readonly IDatabaseRepository<Employee> employeesRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public ProfileController(IDatabaseRepository<Employee> employeesRepository, IAccountService accountService,
            IStringLocalizer<SharedResource> localizer)
        {
            this.employeesRepository = employeesRepository;
            this.accountService = accountService;
            this.localizer = localizer;
        }

        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> GetEmployee([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromForm] string Token)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Employee, bool>> filter = e => e.Uid == uid;

            Employee employee;

            if (string.IsNullOrWhiteSpace(Token))
            {
                employee = await employeesRepository.GetOneAsync(filter);
            }
            else
            {
                UpdateDefinition<Employee> update = Builders<Employee>.Update
                    .Set(e => e.Token, Token);

                DatabaseOperationResult operationResult = await employeesRepository.FindAndUpdateOneAsync(filter, update);

                employee = operationResult.Data as Employee;
            }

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

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = employee
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [JsonModelFilter(typeof(EmployeeUpdateProfileModel), true, new string[] { })]
        public async Task<JsonResult> UpdateProfile([FromHeader(Name = Application.UidHeader)] string Uid,
          EmployeeUpdateProfileModel Model, [FromServices] IFilesService filesService,
          [FromServices] IStorageService storageService)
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

            var update = Builders<Employee>.Update
                .Set(e => e.Name, Model.Name)
                .Set(e => e.Email, Model.Email);

            IFormFile profilePhoto = Request.Form?.Files.Where(file => file.Name == Parameters.ProfilePhoto).FirstOrDefault();

            if (profilePhoto != null)
            {
                string fileName = filesService.CreateFileName(employee.Id.ToString(), profilePhoto);

                var uploadResult = await storageService.StoreFileAsync(storageService.GetConfiguration().EmployeesContainer,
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

                update = update.Set(e => e.ProfilePhoto, uploadResult.url);
            }

            DatabaseOperationResult operationResult = await employeesRepository.FindAndUpdateOneAsync(filter, update);

            employee = operationResult.Data as Employee;

            if (operationResult.Result && employee != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = employee
                };

                return new JsonResult(apiResponse);
            }
            else
            {
                MongoWriteException ex = operationResult.Error as MongoWriteException;

                string innerException = ex?.InnerException?.ToString() ?? "";
                string errorMessage;

                if (innerException.Contains(Employee.MobileNumberUniqueIndex, StringComparison.OrdinalIgnoreCase))
                {
                    errorMessage = localizer["errorDuplicateEmployeeMobileNumber"];
                }
                else if (innerException.Contains(Employee.EmailUniqueIndex, StringComparison.OrdinalIgnoreCase))
                {
                    errorMessage = localizer["errorDuplicateEmployeeEmail"];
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

            UpdateDefinition<Employee> update = Builders<Employee>.Update
                .Set(e => e.Language, Language);

            DatabaseOperationResult operationResult = await employeesRepository.FindAndUpdateOneAsync(filter, update);

            employee = operationResult.Data as Employee;

            if (operationResult.Result && employee != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = employee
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
