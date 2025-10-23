using Hangfire;
using HumHum.Backend.ApiModels;
using HumHum.Backend.Areas.Admins;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Partners.Controllers
{
    [Area("Partners")]
    [Authorize(AuthenticationSchemes = Global.PartnersEmployeesScheme, Policy = Global.PartnerEmployeePolicy, Roles = Global.PartnerEmployeeRole)]
    public class TechnicalSupportController : Controller
    {
        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> SendSupportChatImageMessage([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromForm][Required(ErrorMessage = "errorImageRequired")] IFormFile image,
            [FromServices] IDatabaseRepository<Employee> employeesRepository,
            [FromServices] IAccountService accountService,
            [FromServices] IDatabaseRepository<EmployeeSupportChat> supportChatsRepository,
            [FromServices] IStringLocalizer<SharedResource> localizer,
            [FromServices] IServiceProvider serviceProvider)
        {
            ApiResponse apiResponse;

            if (!ModelState.IsValid || image == null)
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

            Expression<Func<Employee, bool>> filter = e => e.Uid == uid;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee, allowPendingAccount: true);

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

            ObjectId messageId = ObjectId.GenerateNewId();

            IFilesService filesService = serviceProvider.GetService<IFilesService>();

            string fileName = filesService.CreateFileName(messageId.ToString(), image);

            IStorageService storageService = serviceProvider.GetService<IStorageService>();

            (bool result, string url) uploadResult = await storageService
                .StoreFileAsync(storageService.GetConfiguration().SupportChatContainer, fileName, image);

            if (!uploadResult.result)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UploadError,
                    Messages = new() { localizer["errorUploadImage"] }
                };

                return new JsonResult(apiResponse);
            }

            Expression<Func<EmployeeSupportChat, bool>> supportChatFilter = es => es.EmployeeId == employee.Id;

            EmployeeSupportChatMessage chatMessage = new EmployeeSupportChatMessage()
            {
                Id = ObjectId.GenerateNewId(),
                UserId = employee.Id,
                AccountType = SupportChatAccountType.Employee,
                Message = uploadResult.url,
                MessageType = MessageType.Image,
                SendTime = DateTime.UtcNow
            };

            UpdateDefinition<EmployeeSupportChat> supportChatUpdate = Builders<EmployeeSupportChat>.Update
                .Push(es => es.Messages, chatMessage)
                .Set(es => es.UpdatedAt, DateTime.UtcNow);

            DatabaseOperationResult operationResult = await supportChatsRepository.UpdateOneAsync(supportChatFilter, supportChatUpdate);

            if (operationResult.Result != true || operationResult.IsModified != true)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Data = localizer["errorGeneral"]
                };

                return new JsonResult(apiResponse);
            }

            await tryNotifyAdmins(serviceProvider, chatMessage);

            //await tryNotifyEmployees(serviceProvider, chatMessage);

            Expression<Func<Admin, bool>> adminsFilter = a => a.Token != null;

            ProjectionDefinition<Admin> adminsProjection = Builders<Admin>.Projection
                .Include(a => a.Token)
                .Include(a => a.Language);

            var adminsRepository = serviceProvider.GetService<IDatabaseRepository<Admin>>();

            List<Admin> admins = await adminsRepository.GetManyAsync(adminsFilter, adminsProjection);

            /*            Expression<Func<Employee, bool>> employeesFilter = e => e.Token != null;

                        ProjectionDefinition<Employee, string> employeesProjection = Builders<Employee>.Projection
                            .Expression(e => e.Token);

                        var employeesRepository = serviceProvider.GetService<IDatabaseRepository<Employee>>();

                        List<string> employeesTokens = await employeesRepository.GetManyAsAsync(employeesFilter, employeesProjection);

                        List<string> allTokens = adminsTokens.Concat(employeesTokens).ToList();*/

            if (admins.Count > 0)
            {
                var backgroundServiceLocalizer = serviceProvider.GetService<IStringLocalizer<BackgroundServicesResources>>();

                NotificationPayload arabicNotificationPayload = new NotificationPayload()
                {
                    Title = backgroundServiceLocalizer["appName"],
                    Body = string.Format(backgroundServiceLocalizer["newEmployeeSupportMessageAr"], employee.Name),
                    Sound = Notifications.SoundFileName
                };

                NotificationPayload englishNotificationPayload = new NotificationPayload()
                {
                    Title = backgroundServiceLocalizer["appName"],
                    Body = string.Format(backgroundServiceLocalizer["newEmployeeSupportMessageEn"], employee.Name),
                    Sound = Notifications.SoundFileName
                };

                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.EmployeeNewSupportChatMessageEvent },
                    { Notifications.Data,  await JsonConvertUtils.SerializeAsync(chatMessage) }
                };

                var notificationService = serviceProvider.GetService<INotificationService>();

                List<string> adminsArabicTokens = new List<string>();
                List<string> adminsEnglishTokens = new List<string>();

                foreach (Admin a in admins)
                {
                    if (string.IsNullOrWhiteSpace(a.Token))
                    {
                        continue;
                    }

                    if (a.Language == Application.EnglishLanguage)
                    {
                        adminsEnglishTokens.Add(a.Token);
                    }
                    else
                    {
                        adminsArabicTokens.Add(a.Token);
                    }
                }

                BackgroundJob.Enqueue(() => notificationService.NotifyAdminsAsync(arabicNotificationPayload, dataPayload, adminsArabicTokens, null));

                BackgroundJob.Enqueue(() => notificationService.NotifyAdminsAsync(englishNotificationPayload, dataPayload, adminsEnglishTokens, null));
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = chatMessage
            };

            return new JsonResult(apiResponse);
        }

        private async Task<bool> tryNotifyAdmins(IServiceProvider serviceProvider, EmployeeSupportChatMessage message)
        {
            try
            {
                var adminsHub = serviceProvider.GetService<IHubContext<AdminsSupportChatHub>>();

                await adminsHub.Clients.All.SendAsync("NewEmployeeMessage", message);

                return true;
            }
            catch (Exception ex)
            {
                var logger = serviceProvider.GetService<ILogger<TechnicalSupportController>>();

                logger.LogWarning(LoggingEvents.NotifyAdminsEmployeeChatMessage, ex, "Failed to notify admins");
            }

            return false;
        }
    }
}
