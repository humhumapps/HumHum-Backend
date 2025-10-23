using HumHum.Backend.ApiModels;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Partners.Controllers
{
    [Area("Partners")]
    [Authorize(AuthenticationSchemes = Global.PartnersEmployeesScheme, Policy = Global.PartnerEmployeePolicy, Roles = Global.PartnerEmployeeRole)]
    public class NotificationsController : Controller
    {
        private readonly IDatabaseRepository<Employee> employeesRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public NotificationsController(IDatabaseRepository<Employee> employeesRepository, IAccountService accountService,
            IStringLocalizer<SharedResource> localizer)
        {
            this.employeesRepository = employeesRepository;
            this.accountService = accountService;
            this.localizer = localizer;
        }

        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> ChangeSettings([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] bool EnableNotifications = true)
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
                .Set(e => e.EnableNotifications, EnableNotifications);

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
