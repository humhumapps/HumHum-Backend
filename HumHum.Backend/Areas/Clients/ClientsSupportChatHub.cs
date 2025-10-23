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

namespace HumHum.Backend.Areas.Clients
{
    [Authorize(AuthenticationSchemes = Global.ClientsScheme, Policy = Global.ClientPolicy, Roles = Global.ClientRole)]
    public class ClientsSupportChatHub : Hub
    {
        private readonly IDatabaseRepository<Client> clientsRepository;
        private readonly IDatabaseRepository<ClientSupportTicket> supportTicketRepository;
        private readonly IAccountService accountService;
        private readonly IServiceProvider serviceProvider;
        private readonly IStringLocalizer<SharedResource> localizer;
        private readonly ILogger<ClientsSupportChatHub> logger;

        public ClientsSupportChatHub(IDatabaseRepository<Client> clientsRepository,
            IDatabaseRepository<ClientSupportTicket> supportTicketRepository, IAccountService accountService,
            IServiceProvider serviceProvider, IStringLocalizer<SharedResource> localizer,
            ILogger<ClientsSupportChatHub> logger)
        {
            this.clientsRepository = clientsRepository;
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

            string clientUid = Context.User.FindFirst(Global.Uid)?.Value ?? "";

            ObjectId uid = new ObjectId(clientUid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client, allowPendingAccount: true);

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

            Expression<Func<ClientSupportTicket, bool>> supportChatFilter = cs => cs.Id == supportTicketObjectId && cs.ClientId == client.Id;

            ClientSupportTicket supportTicket = await supportTicketRepository.GetOneAsync(supportChatFilter);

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

            string clientUid = Context.User.FindFirst(Global.Uid)?.Value ?? "";

            ObjectId uid = new ObjectId(clientUid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client, allowPendingAccount: true);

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

            Expression<Func<ClientSupportTicket, bool>> supportChatFilter = cs => cs.Id == supportTicketObjectId && cs.ClientId == client.Id;

            ClientSupportTicket supportTicket = await supportTicketRepository.GetOneAsync(supportChatFilter);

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

            ClientSupportChatMessage chatMessage = new ClientSupportChatMessage()
            {
                Id = ObjectId.GenerateNewId(),
                UserId = client.Id,
                TicketId = supportTicket.Id,
                AccountType = SupportChatAccountType.Client,
                Message = message,
                MessageType = messageType.Value,
                SendTime = DateTime.UtcNow
            };

            UpdateDefinition<ClientSupportTicket> supportChatUpdate = Builders<ClientSupportTicket>.Update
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
                    Body = string.Format(backgroundServiceLocalizer["newClientSupportMessageAr"], client.Name),
                    Sound = Notifications.SoundFileName
                };

                NotificationPayload englishNotificationPayload = new NotificationPayload()
                {
                    Title = backgroundServiceLocalizer["appName"],
                    Body = string.Format(backgroundServiceLocalizer["newClientSupportMessageEn"], client.Name),
                    Sound = Notifications.SoundFileName
                };

                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.ClientNewSupportChatMessageEvent },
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

                await adminsHub.Clients.All.SendAsync("NewClientMessage", supportTicketId);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.NotifyAdminsClientChatMessage, ex, "Failed to notify admins");
            }

            return false;
        }

        /*private async Task<bool> tryNotifyEmployees(ClientSupportChatMessage message)
        {
            try
            {
                var employeesHub = serviceProvider.GetService<IHubContext<EmployeesSupportChatHub>>();

                await employeesHub.Clients.All.SendAsync("NewClientMessage", message);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.NotifyEmployeesClientChatMessage, ex, "Failed to notify employees");
            }

            return false;
        }*/
    }
}
