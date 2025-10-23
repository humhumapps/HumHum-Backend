using Hangfire;
using HumHum.Backend.ApiModels;
using HumHum.Backend.Areas.Captains;
using HumHum.Backend.Areas.Clients;
using HumHum.Backend.Areas.Partners;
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
using System.Security.Claims;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Admins
{
    [Authorize(AuthenticationSchemes = Global.AdminsScheme, Policy = Global.AdminPolicy)]
    public class AdminsSupportChatHub : Hub
    {
        private readonly IServiceProvider serviceProvider;
        private readonly IStringLocalizer<SharedResource> localizer;
        private readonly ILogger<AdminsSupportChatHub> logger;

        public AdminsSupportChatHub(IServiceProvider serviceProvider, IStringLocalizer<SharedResource> localizer,
            ILogger<AdminsSupportChatHub> logger)
        {
            this.serviceProvider = serviceProvider;
            this.localizer = localizer;
            this.logger = logger;
        }

        public async Task<ApiResponse> GetCaptainChatMessages(string supportTicketId)
        {
            bool parseResult = ObjectId.TryParse(supportTicketId, out ObjectId supportTicketObjectId);

            ApiResponse apiResponse;

            if (!parseResult)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new() { localizer["errorInvalidInput"] }
                };

                return apiResponse;
            }

            Expression<Func<CaptainSupportTicket, bool>> supportChatFilter = cs => cs.Id == supportTicketObjectId;

            IDatabaseRepository<CaptainSupportTicket> supportTicketRepository = serviceProvider.GetService<IDatabaseRepository<CaptainSupportTicket>>();

            CaptainSupportTicket supportChat = await supportTicketRepository.GetOneAsync(supportChatFilter);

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

        public async Task<ApiResponse> SendCaptainMessage(string supportTicketId, string message, MessageType? messageType)
        {
            ApiResponse apiResponse;

            bool parseResult = ObjectId.TryParse(supportTicketId, out ObjectId supportTicketObjectId);

            if (!parseResult)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new() { localizer["errorInvalidInput"] }
                };

                return apiResponse;
            }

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

            var claims = Context.User;

            if (claims == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountDoesNotExist,
                    Messages = new() { localizer["errorAccountNotFound"] }
                };

                return apiResponse;
            }

            Admin admin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Parameters.PhotoUrl).Value,
            };

            Expression<Func<CaptainSupportTicket, bool>> supportChatFilter = cs => cs.Id == supportTicketObjectId;

            IDatabaseRepository<CaptainSupportTicket> supportTicketRepository = serviceProvider.GetService<IDatabaseRepository<CaptainSupportTicket>>();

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
                UserId = admin.Id,
                AccountType = SupportChatAccountType.Admin,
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

            await ChatHubUtils.TryNotifyUser<CaptainsSupportChatHub, CaptainSupportChatMessage>(supportTicket.CaptainId.ToString(), chatMessage, serviceProvider, logger);

            Expression<Func<Captain, bool>> captainFilter = c => c.Id == supportTicket.CaptainId;

            ProjectionDefinition<Captain> projection = Builders<Captain>.Projection
                .Include(c => c.Token)
                .Include(c => c.Language)
                .Include(c => c.EnableNotifications);

            var captainsRepository = serviceProvider.GetService<IDatabaseRepository<Captain>>();

            Captain captain = await captainsRepository.GetOneAsync(captainFilter, projection);

            if (captain?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.CaptainNewSupportChatMessageEvent },
                    { Notifications.Data, await JsonConvertUtils.SerializeAsync(chatMessage) }
                };

                var backgroundServiceLocalizer = serviceProvider.GetService<IStringLocalizer<BackgroundServicesResources>>();

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = backgroundServiceLocalizer["appName"],
                    EnglishTitle = backgroundServiceLocalizer["appName"],
                    ArabicMessage = backgroundServiceLocalizer["newTechnicalSupportMessageAr"],
                    EnglishMessage = backgroundServiceLocalizer["newTechnicalSupportMessageEn"],
                    Link = null,
                    Data = dataPayload,
                    IsRead = false,
                    Time = DateTime.UtcNow
                };

                var notificationStorage = serviceProvider.GetService<INotificationStorageService>();

                BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(captain.Id, appNotification));

                if (!string.IsNullOrWhiteSpace(captain?.Token))
                {
                    NotificationPayload notificationPayload;

                    if (captain.Language == Application.EnglishLanguage)
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = appNotification.EnglishTitle,
                            Body = appNotification.EnglishMessage,
                            Sound = Notifications.SoundFileName,
                        };
                    }
                    else
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = appNotification.ArabicTitle,
                            Body = appNotification.ArabicMessage,
                            Sound = Notifications.SoundFileName,
                        };
                    }

                    var notificationService = serviceProvider.GetService<INotificationService>();

                    BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(notificationPayload, dataPayload, captain.Token, null, null));
                }
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = chatMessage
            };

            return apiResponse;
        }

        public async Task<ApiResponse> GetClientChatMessages(string supportTicketId)
        {
            bool parseResult = ObjectId.TryParse(supportTicketId, out ObjectId supportTicketObjectId);

            ApiResponse apiResponse;

            if (!parseResult)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new() { localizer["errorInvalidInput"] }
                };

                return apiResponse;
            }

            Expression<Func<ClientSupportTicket, bool>> supportChatFilter = cs => cs.Id == supportTicketObjectId;

            IDatabaseRepository<ClientSupportTicket> supportTicketRepository = serviceProvider.GetService<IDatabaseRepository<ClientSupportTicket>>();

            ClientSupportTicket supportChat = await supportTicketRepository.GetOneAsync(supportChatFilter);

            if (supportChat != null)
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
                    Code = ApiCodes.SupportTicketNotFound,
                    Messages = new() { localizer["errorSupportTicketNotFound"] }
                };
            }

            return apiResponse;
        }

        public async Task<ApiResponse> SendClientMessage(string supportTicketId, string message, MessageType? messageType)
        {
            ApiResponse apiResponse;

            bool parseResult = ObjectId.TryParse(supportTicketId, out ObjectId supportTicketObjectId);

            if (!parseResult)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new() { localizer["errorInvalidInput"] }
                };

                return apiResponse;
            }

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

            var claims = Context.User;

            if (claims == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountDoesNotExist,
                    Messages = new() { localizer["errorAccountNotFound"] }
                };

                return apiResponse;
            }

            Admin admin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Parameters.PhotoUrl).Value,
            };

            Expression<Func<ClientSupportTicket, bool>> supportChatFilter = cs => cs.Id == supportTicketObjectId;

            IDatabaseRepository<ClientSupportTicket> supportTicketRepository = serviceProvider.GetService<IDatabaseRepository<ClientSupportTicket>>();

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
                UserId = admin.Id,
                TicketId = supportTicket.Id,
                AccountType = SupportChatAccountType.Admin,
                Message = message,
                MessageType = messageType.Value,
                SendTime = DateTime.UtcNow
            };

            UpdateDefinition<ClientSupportTicket> supportChatUpdate = Builders<ClientSupportTicket>.Update
                .Push(cs => cs.Messages, chatMessage)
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

            await ChatHubUtils.TryNotifyUser<ClientsSupportChatHub, ClientSupportChatMessage>(supportTicket.ClientId.ToString(), chatMessage, serviceProvider, logger);

            Expression<Func<Client, bool>> clientFilter = c => c.Id == supportTicket.ClientId;

            ProjectionDefinition<Client> projection = Builders<Client>.Projection
                .Include(c => c.Token)
                .Include(c => c.Language)
                .Include(c => c.EnableNotifications);

            var clientsRepository = serviceProvider.GetService<IDatabaseRepository<Client>>();

            Client client = await clientsRepository.GetOneAsync(clientFilter, projection);

            if (client?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.ClientNewSupportChatMessageEvent },
                    { Notifications.Data, await JsonConvertUtils.SerializeAsync(chatMessage) }
                };

                var backgroundServiceLocalizer = serviceProvider.GetService<IStringLocalizer<BackgroundServicesResources>>();

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = backgroundServiceLocalizer["appName"],
                    EnglishTitle = backgroundServiceLocalizer["appName"],
                    ArabicMessage = backgroundServiceLocalizer["newTechnicalSupportMessageAr"],
                    EnglishMessage = backgroundServiceLocalizer["newTechnicalSupportMessageEn"],
                    Link = null,
                    Data = dataPayload,
                    IsRead = false,
                    Time = DateTime.UtcNow
                };

                var notificationStorage = serviceProvider.GetService<INotificationStorageService>();

                BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToClient(client.Id, appNotification));

                if (!string.IsNullOrWhiteSpace(client?.Token))
                {
                    NotificationPayload notificationPayload;

                    if (client.Language == Application.EnglishLanguage)
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = appNotification.EnglishTitle,
                            Body = appNotification.EnglishMessage,
                            Sound = Notifications.SoundFileName,
                        };
                    }
                    else
                    {
                        notificationPayload = new NotificationPayload()
                        {
                            Title = appNotification.ArabicTitle,
                            Body = appNotification.ArabicMessage,
                            Sound = Notifications.SoundFileName,
                        };
                    }

                    var notificationService = serviceProvider.GetService<INotificationService>();

                    BackgroundJob.Enqueue(() => notificationService.NotifyClientAsync(notificationPayload, dataPayload, client.Token, null));
                }
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = chatMessage
            };

            return apiResponse;
        }

        public async Task<ApiResponse> GetEmployeeChatMessages(string employeeId)
        {
            bool parseResult = ObjectId.TryParse(employeeId, out ObjectId employeeObjectId);

            ApiResponse apiResponse;

            if (!parseResult)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountDoesNotExist,
                    Messages = new() { localizer["errorAccountNotFound"] }
                };

                return apiResponse;
            }

            Expression<Func<EmployeeSupportChat, bool>> supportChatFilter = es => es.EmployeeId == employeeObjectId;

            IDatabaseRepository<EmployeeSupportChat> supportChatsRepository = serviceProvider.GetService<IDatabaseRepository<EmployeeSupportChat>>();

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
                EmployeeId = employeeObjectId,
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

        public async Task<ApiResponse> SendEmployeeMessage(string employeeId, string message, MessageType? messageType)
        {
            ApiResponse apiResponse;

            bool parseResult = ObjectId.TryParse(employeeId, out ObjectId employeeObjectId);

            if (!parseResult)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountDoesNotExist,
                    Messages = new() { localizer["errorAccountNotFound"] }
                };

                return apiResponse;
            }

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

            var claims = Context.User;

            if (claims == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AccountDoesNotExist,
                    Messages = new() { localizer["errorAccountNotFound"] }
                };

                return apiResponse;
            }

            Admin admin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Parameters.PhotoUrl).Value,
            };

            Expression<Func<EmployeeSupportChat, bool>> supportChatFilter = es => es.EmployeeId == employeeObjectId;

            EmployeeSupportChatMessage chatMessage = new EmployeeSupportChatMessage()
            {
                Id = ObjectId.GenerateNewId(),
                UserId = admin.Id,
                AccountType = SupportChatAccountType.Admin,
                Message = message,
                MessageType = messageType.Value,
                SendTime = DateTime.UtcNow
            };

            UpdateDefinition<EmployeeSupportChat> supportChatUpdate = Builders<EmployeeSupportChat>.Update
                .Push(es => es.Messages, chatMessage)
                .Set(es => es.UpdatedAt, DateTime.UtcNow);

            IDatabaseRepository<EmployeeSupportChat> supportChatsRepository = serviceProvider.GetService<IDatabaseRepository<EmployeeSupportChat>>();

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

            await ChatHubUtils.TryNotifyUser<PartnersEmployeesSupportChatHub, EmployeeSupportChatMessage>(employeeId, chatMessage, serviceProvider, logger);

            Expression<Func<Employee, bool>> employeeFilter = e => e.Id == employeeObjectId;

            ProjectionDefinition<Employee> projection = Builders<Employee>.Projection
                .Include(e => e.Token)
                .Include(e => e.Language)
                .Include(e => e.EnableNotifications);

            var employeesRepository = serviceProvider.GetService<IDatabaseRepository<Employee>>();

            Employee employee = await employeesRepository.GetOneAsync(employeeFilter, projection);

            if (employee?.EnableNotifications == true && !string.IsNullOrWhiteSpace(employee?.Token))
            {
                var backgroundServiceLocalizer = serviceProvider.GetService<IStringLocalizer<BackgroundServicesResources>>();

                NotificationPayload notificationPayload;

                if (employee.Language == Application.EnglishLanguage)
                {
                    notificationPayload = new NotificationPayload()
                    {
                        Title = backgroundServiceLocalizer["appName"],
                        Body = backgroundServiceLocalizer["newTechnicalSupportMessageEn"],
                        Sound = Notifications.SoundFileName,
                    };
                }
                else
                {
                    notificationPayload = new NotificationPayload()
                    {
                        Title = backgroundServiceLocalizer["appName"],
                        Body = backgroundServiceLocalizer["newTechnicalSupportMessageAr"],
                        Sound = Notifications.SoundFileName,
                    };
                }

                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.EmployeeNewSupportChatMessageEvent },
                    { Notifications.Data, await JsonConvertUtils.SerializeAsync(chatMessage) }
                };

                var notificationService = serviceProvider.GetService<INotificationService>();

                BackgroundJob.Enqueue(() => notificationService.NotifyEmployeeAsync(notificationPayload, dataPayload, employee.Token, null));
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = chatMessage
            };

            return apiResponse;
        }
    }
}
