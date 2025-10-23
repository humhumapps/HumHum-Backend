using Hangfire;
using HumHum.Backend.ApiModels;
using HumHum.Backend.Areas.Admins;
using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Partners
{
    [Authorize(AuthenticationSchemes = Global.PartnersEmployeesScheme, Policy = Global.PartnerEmployeePolicy, Roles = Global.PartnerEmployeeRole)]
    public class PartnersEmployeesSupportChatHub : Hub
    {
        private readonly IDatabaseRepository<Employee> employeesRepository;
        private readonly IDatabaseRepository<EmployeeSupportChat> supportChatsRepository;
        private readonly IAccountService accountService;
        private readonly IServiceProvider serviceProvider;
        private readonly IStringLocalizer<SharedResource> localizer;
        private readonly ILogger<PartnersEmployeesSupportChatHub> logger;

        public PartnersEmployeesSupportChatHub(IDatabaseRepository<Employee> employeesRepository,
            IDatabaseRepository<EmployeeSupportChat> supportChatsRepository, IAccountService accountService,
            IServiceProvider serviceProvider, IStringLocalizer<SharedResource> localizer,
            ILogger<PartnersEmployeesSupportChatHub> logger)
        {
            this.employeesRepository = employeesRepository;
            this.supportChatsRepository = supportChatsRepository;
            this.accountService = accountService;
            this.serviceProvider = serviceProvider;
            this.localizer = localizer;
            this.logger = logger;
        }

        public async Task<ApiResponse> GetMessages()
        {
            string employeeUid = Context.User.FindFirst(Global.Uid)?.Value ?? "";

            ObjectId uid = new ObjectId(employeeUid);

            Expression<Func<Employee, bool>> filter = e => e.Uid == uid;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee, allowPendingAccount: true);

            ApiResponse apiResponse;

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return apiResponse;
            }

            Expression<Func<EmployeeSupportChat, bool>> supportChatFilter = es => es.EmployeeId == employee.Id;

            EmployeeSupportChat supportChat = await supportChatsRepository.GetOneAsync(supportChatFilter);

            if (supportChat != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = supportChat
                };

                return apiResponse;
            }

            DateTime now = DateTime.UtcNow;

            supportChat = new EmployeeSupportChat()
            {
                EmployeeId = employee.Id,
                Messages = new List<EmployeeSupportChatMessage>(),
                CreatedAt = now,
                UpdatedAt = now
            };

            DatabaseOperationResult operationResult = await supportChatsRepository.InsertOneAsync(supportChat);

            if (operationResult.Result)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = supportChat
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new List<string>() { localizer["errorGeneral"] }
                };
            }

            return apiResponse;
        }

        public async Task<ApiResponse> SendMessage(string message, MessageType? messageType)
        {
            ApiResponse apiResponse;

            if (string.IsNullOrWhiteSpace(message) || messageType == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new List<string>() { localizer["errorInvalidInput"] }
                };

                return apiResponse;
            }

            string employeeUid = Context.User.FindFirst(Global.Uid)?.Value ?? "";

            ObjectId uid = new ObjectId(employeeUid);

            Expression<Func<Employee, bool>> filter = e => e.Uid == uid;

            Employee employee = await this.employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee, allowPendingAccount: true);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return apiResponse;
            }

            Expression<Func<EmployeeSupportChat, bool>> supportChatFilter = es => es.EmployeeId == employee.Id;

            EmployeeSupportChatMessage chatMessage = new EmployeeSupportChatMessage()
            {
                Id = ObjectId.GenerateNewId(),
                UserId = employee.Id,
                AccountType = SupportChatAccountType.Employee,
                Message = message,
                MessageType = messageType.Value,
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
                    Messages = new List<string>() { localizer["errorGeneral"] }
                };

                return apiResponse;
            }

            await tryNotifyAdmins(chatMessage);

            Expression<Func<Admin, bool>> adminsFilter = a => a.Token != null;

            ProjectionDefinition<Admin> adminsProjection = Builders<Admin>.Projection
                .Include(a => a.Token)
                .Include(a => a.Language);

            var adminsRepository = serviceProvider.GetService<IDatabaseRepository<Admin>>();

            List<Admin> admins = await adminsRepository.GetManyAsync(adminsFilter, adminsProjection);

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

            return apiResponse;
        }

        private async Task<bool> tryNotifyAdmins(EmployeeSupportChatMessage message)
        {
            try
            {
                var adminsHub = serviceProvider.GetService<IHubContext<AdminsSupportChatHub>>();

                await adminsHub.Clients.All.SendAsync("NewEmployeeMessage", message);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.NotifyAdminsEmployeeChatMessage, ex, "Failed to notify admins");
            }

            return false;
        }
    }
}
