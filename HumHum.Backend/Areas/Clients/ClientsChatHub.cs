using Hangfire;
using HumHum.Backend.ApiModels;
using HumHum.Backend.Areas.Captains;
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
    public class ClientsChatHub : Hub
    {
        private readonly IDatabaseRepository<Client> clientsRepository;
        private readonly IDatabaseRepository<Order> ordersRepository;
        private readonly IDatabaseRepository<OrderChat> ordersChatsRepository;
        private readonly IAccountService accountService;
        private readonly IServiceProvider serviceProvider;
        private readonly IStringLocalizer<SharedResource> localizer;
        private readonly ILogger<ClientsChatHub> logger;

        public ClientsChatHub(IDatabaseRepository<Client> clientsRepository, IDatabaseRepository<Order> ordersRepository,
            IDatabaseRepository<OrderChat> ordersChatsRepository, IAccountService accountService,
            IServiceProvider serviceProvider, IStringLocalizer<SharedResource> localizer,
            ILogger<ClientsChatHub> logger)
        {
            this.clientsRepository = clientsRepository;
            this.ordersRepository = ordersRepository;
            this.ordersChatsRepository = ordersChatsRepository;
            this.accountService = accountService;
            this.serviceProvider = serviceProvider;
            this.localizer = localizer;
            this.logger = logger;
        }

        public async Task<ApiResponse> GetMessages(string orderId)
        {
            ApiResponse apiResponse;

            if (string.IsNullOrWhiteSpace(orderId))
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new List<string>() { localizer["errorNotFound"] }
                };

                return apiResponse;
            }

            string clientUid = Context.User.FindFirst(Global.Uid)?.Value ?? "";

            ObjectId uid = new ObjectId(clientUid);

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

                return apiResponse;
            }

            ObjectId orderObjectId = new ObjectId(orderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            ProjectionDefinition<Order> projection = Builders<Order>.Projection
                .Include(o => o.ClientId)
                .Include(o => o.CaptainId)
                .Include(o => o.OrderStatus);

            Order order = await ordersRepository.GetOneAsync(orderFilter, projection);

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return apiResponse;
            }

            if (order.ClientId != client.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherClientOrder,
                    Messages = new() { localizer["errorOtherClientOrder"] }
                };

                return apiResponse;
            }

            if (order.OrderStatus != OrderStatus.AcceptedByCaptain && order.OrderStatus != OrderStatus.CaptainPickedUp)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[Order.GetOrderStatusDescription(order.OrderStatus)] }
                };

                return apiResponse;
            }

            Expression<Func<OrderChat, bool>> orderChatFilter = o => o.OrderId == order.Id
                && o.ClientId == order.ClientId && o.CaptainId == order.CaptainId;

            OrderChat orderChat = await ordersChatsRepository.GetOneAsync(orderChatFilter);

            if (orderChat != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = orderChat
                };

                return apiResponse;
            }

            orderChat = new OrderChat()
            {
                OrderId = order.Id,
                ClientId = order.ClientId,
                CaptainId = order.CaptainId.Value,
                Messages = new List<OrderChatMessage>()
            };

            DatabaseOperationResult operationResult = await ordersChatsRepository.InsertOneAsync(orderChat);

            if (operationResult.Result)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = orderChat
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Data = localizer["errorGeneral"]
                };
            }

            return apiResponse;
        }

        public async Task<ApiResponse> SendMessage(string orderId, string message, MessageType? messageType)
        {
            ApiResponse apiResponse;

            if (string.IsNullOrWhiteSpace(orderId))
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new List<string>() { localizer["errorNotFound"] }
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

            string clientUid = Context.User.FindFirst(Global.Uid)?.Value ?? "";

            ObjectId uid = new ObjectId(clientUid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await this.clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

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

            ObjectId orderObjectId = new ObjectId(orderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            ProjectionDefinition<Order> projection = Builders<Order>.Projection
                .Include(o => o.ClientId)
                .Include(o => o.CaptainId)
                .Include(o => o.OrderStatus);

            Order order = await ordersRepository.GetOneAsync(orderFilter, projection);

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return apiResponse;
            }

            if (order.ClientId != client.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherClientOrder,
                    Messages = new() { localizer["errorOtherClientOrder"] }
                };

                return apiResponse;
            }

            if (order.OrderStatus != OrderStatus.AcceptedByCaptain && order.OrderStatus != OrderStatus.CaptainPickedUp)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[Order.GetOrderStatusDescription(order.OrderStatus)] }
                };

                return apiResponse;
            }

            Expression<Func<OrderChat, bool>> orderChatFilter = o => o.OrderId == order.Id
                && o.ClientId == order.ClientId && o.CaptainId == order.CaptainId;

            OrderChatMessage chatMessage = new OrderChatMessage()
            {
                Id = ObjectId.GenerateNewId(),
                UserId = client.Id,
                OrderId = order.Id,
                AccountType = AccountType.Client,
                Message = message,
                MessageType = messageType.Value,
                SendTime = DateTime.UtcNow
            };

            UpdateDefinition<OrderChat> orderChatUpdate = Builders<OrderChat>.Update
                .Push(o => o.Messages, chatMessage);

            DatabaseOperationResult operationResult = await ordersChatsRepository.UpdateOneAsync(orderChatFilter, orderChatUpdate);

            if (operationResult.Result != true || operationResult.IsModified != true)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Data = localizer["errorGeneral"]
                };

                return apiResponse;
            }

            await tryNotifyUser(order.CaptainId.Value.ToString(), chatMessage);

            Expression<Func<Captain, bool>> captainFilter = c => c.Id == order.CaptainId && c.Token != null;

            ProjectionDefinition<Captain> captainProjection = Builders<Captain>.Projection
                .Include(c => c.Uid)
                .Include(c => c.Token)
                .Include(c => c.Language)
                .Include(c => c.EnableNotifications);

            var captainsRepository = serviceProvider.GetService<IDatabaseRepository<Captain>>();

            Captain captain = await captainsRepository.GetOneAsync(captainFilter);

            if (captain?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.CaptainNewOrderChatMessageEvent },
                    { Notifications.Data, await JsonConvertUtils.SerializeAsync(chatMessage) },
                    { Notifications.Uid, captain.Uid.ToString() }
                };

                var backgroundServiceLocalizer = serviceProvider.GetService<IStringLocalizer<BackgroundServicesResources>>();

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = backgroundServiceLocalizer["appName"],
                    EnglishTitle = backgroundServiceLocalizer["appName"],
                    ArabicMessage = string.Format(backgroundServiceLocalizer["newCaptainMessageAr"], client.Name),
                    EnglishMessage = string.Format(backgroundServiceLocalizer["newCaptainMessageEn"], client.Name),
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

        private async Task<bool> tryNotifyUser(string userId, OrderChatMessage message)
        {
            try
            {
                var captainsHub = serviceProvider.GetService<IHubContext<CaptainsChatHub>>();

                await captainsHub.Clients.User(userId).SendAsync("NewMessage", message);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.NotifyCaptainChatMessage, ex, "Failed to notify captain");
            }

            return false;
        }
    }
}
