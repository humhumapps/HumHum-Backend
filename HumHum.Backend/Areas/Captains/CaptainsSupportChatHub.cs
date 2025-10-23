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

namespace HumHum.Backend.Areas.Captains
{
    [Authorize(AuthenticationSchemes = Global.CaptainsScheme, Policy = Global.CaptainPolicy, Roles = Global.CaptainRole)]
    public class CaptainsSupportChatHub : Hub
    {
        private readonly IDatabaseRepository<Captain> captainsRepository;
        private readonly IDatabaseRepository<CaptainSupportTicket> supportTicketRepository;
        private readonly IAccountService accountService;
        private readonly IServiceProvider serviceProvider;
        private readonly IStringLocalizer<SharedResource> localizer;
        private readonly ILogger<CaptainsSupportChatHub> logger;

        public CaptainsSupportChatHub(IDatabaseRepository<Captain> captainsRepository,
            IDatabaseRepository<CaptainSupportTicket> supportTicketRepository, IAccountService accountService,
            IServiceProvider serviceProvider, IStringLocalizer<SharedResource> localizer,
            ILogger<CaptainsSupportChatHub> logger)
        {
            this.captainsRepository = captainsRepository;
            this.supportTicketRepository = supportTicketRepository;
            this.accountService = accountService;
            this.serviceProvider = serviceProvider;
            this.localizer = localizer;
            this.logger = logger;
        }

        public async Task<ApiResponse> GetMessages(string supportTicketId)
        {
            ApiResponse apiResponse;

            if (!ObjectId.TryParse(supportTicketId, out ObjectId supportTicketObjectId))
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new List<string>() { localizer["errorInvalidInput"] }
                };

                return apiResponse;
            }

            string captainUid = Context.User.FindFirst(Global.Uid)?.Value ?? "";

            ObjectId uid = new ObjectId(captainUid);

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

                return apiResponse;
            }

            Expression<Func<CaptainSupportTicket, bool>> supportChatFilter = cs => cs.Id == supportTicketObjectId && cs.CaptainId == captain.Id;

            CaptainSupportTicket supportTicket = await supportTicketRepository.GetOneAsync(supportChatFilter);

            if (supportTicket != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = supportTicket
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.SupportTicketNotFound,
                    Messages = new() { localizer["errorSupportTicketNotFound"] }
                };
            }

            return apiResponse;
        }

        public async Task<ApiResponse> SendMessage(string supportTicketId, string message, MessageType? messageType)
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

            if (!ObjectId.TryParse(supportTicketId, out ObjectId supportTicketObjectId))
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new List<string>() { localizer["errorInvalidInput"] }
                };

                return apiResponse;
            }

            string captainUid = Context.User.FindFirst(Global.Uid)?.Value ?? "";

            ObjectId uid = new ObjectId(captainUid);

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

                return apiResponse;
            }

            Expression<Func<CaptainSupportTicket, bool>> supportChatFilter = cs => cs.Id == supportTicketObjectId && cs.CaptainId == captain.Id;

            CaptainSupportTicket supportTicket = await supportTicketRepository.GetOneAsync(supportChatFilter);

            if (supportTicket == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.SupportTicketNotFound,
                    Messages = new() { localizer["errorSupportTicketNotFound"] }
                };

                return apiResponse;
            }

            if (supportTicket.Status == SupportTicketStatus.Processed)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AlreadyClosedSupportTicket,
                    Messages = new() { localizer["errorClosedTicket"] }
                };

                return apiResponse;
            }

            CaptainSupportChatMessage chatMessage = new CaptainSupportChatMessage()
            {
                Id = ObjectId.GenerateNewId(),
                UserId = captain.Id,
                AccountType = SupportChatAccountType.Captain,
                Message = message,
                MessageType = messageType.Value,
                SendTime = DateTime.UtcNow
            };

            UpdateDefinition<CaptainSupportTicket> supportChatUpdate = Builders<CaptainSupportTicket>.Update
                .Push(cs => cs.Messages, chatMessage)
                .Set(cs => cs.Status, SupportTicketStatus.Processing)
                .Set(cs => cs.UpdatedAt, DateTime.UtcNow);

            DatabaseOperationResult operationResult = await supportTicketRepository.UpdateOneAsync(supportChatFilter, supportChatUpdate);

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

            await tryNotifyAdmins(supportTicket.Id.ToString());

            //await tryNotifyEmployees(chatMessage);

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
                    Body = string.Format(backgroundServiceLocalizer["newCaptainSupportMessageAr"], captain.Name),
                    Sound = Notifications.SoundFileName
                };

                NotificationPayload englishNotificationPayload = new NotificationPayload()
                {
                    Title = backgroundServiceLocalizer["appName"],
                    Body = string.Format(backgroundServiceLocalizer["newCaptainSupportMessageEn"], captain.Name),
                    Sound = Notifications.SoundFileName
                };

                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.CaptainNewSupportChatMessageEvent },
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

        private async Task<bool> tryNotifyAdmins(string supportTicketId)
        {
            try
            {
                var adminsHub = serviceProvider.GetService<IHubContext<AdminsSupportChatHub>>();

                await adminsHub.Clients.All.SendAsync("NewCaptainMessage", supportTicketId);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.NotifyAdminsCaptainChatMessage, ex, "Failed to notify admins");
            }

            return false;
        }
        /*
                private async Task<bool> tryNotifyEmployees(CaptainSupportChatMessage message)
                {
                    try
                    {
                        var employeesHub = serviceProvider.GetService<IHubContext<EmployeesSupportChatHub>>();

                        await employeesHub.Clients.All.SendAsync("NewCaptainMessage", message);

                        return true;
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(LoggingEvents.NotifyEmployeesCaptainChatMessage, ex, "Failed to notify employees");
                    }

                    return false;
                }*/
    }
}
