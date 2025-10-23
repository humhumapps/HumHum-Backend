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
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Clients.Controllers
{
    [Area("Clients")]
    [Authorize(AuthenticationSchemes = Global.ClientsScheme, Policy = Global.ClientPolicy, Roles = Global.ClientRole)]
    public class NotificationsController : Controller
    {
        private readonly IDatabaseRepository<Client> clientsRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public NotificationsController(IDatabaseRepository<Client> clientsRepository, IAccountService accountService,
            IStringLocalizer<SharedResource> localizer)
        {
            this.clientsRepository = clientsRepository;
            this.accountService = accountService;
            this.localizer = localizer;
        }

        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetNotifications([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromServices] IDatabaseRepository<Client> clientsRepository,
            [FromServices] IAccountService accountService,
            [FromServices] IComplexQueriesRepository notificationsRepository,
            [FromServices] IStringLocalizer<SharedResource> localizer, int page = 1)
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

            IReadOnlyList<ClientNotification> notifications = await notificationsRepository.GetClientNotifications(client.Id);

            PaginationModel<ClientNotification> model = new PaginationModel<ClientNotification>(1,
                notifications.Count, notifications.Count, notifications);

            apiResponse = new ApiResponse()
            {
                Code = ApiCodes.Success,
                Data = model
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> ChangeSettings([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromForm] bool EnableNotifications = true)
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
                .Set(c => c.EnableNotifications, EnableNotifications);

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
