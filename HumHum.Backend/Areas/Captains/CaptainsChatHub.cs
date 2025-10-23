using Hangfire;
using HumHum.Backend.ApiModels;
using HumHum.Backend.Areas.Clients;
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
    public class CaptainsChatHub : Hub
    {
        private readonly IDatabaseRepository<Captain> captainsRepository;
        private readonly IDatabaseRepository<Order> ordersRepository;
        private readonly IDatabaseRepository<OrderChat> ordersChatsRepository;
        private readonly IAccountService accountService;
        private readonly IServiceProvider serviceProvider;
        private readonly IStringLocalizer<SharedResource> localizer;
        private readonly ILogger<CaptainsChatHub> logger;

        public CaptainsChatHub(IDatabaseRepository<Captain> captainsRepository, IDatabaseRepository<Order> ordersRepository,
            IDatabaseRepository<OrderChat> ordersChatsRepository, IAccountService accountService,
            IServiceProvider serviceProvider, IStringLocalizer<SharedResource> localizer,
            ILogger<CaptainsChatHub> logger)
        {
            this.captainsRepository = captainsRepository;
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

            string captainUid = Context.User.FindFirst(Global.Uid)?.Value ?? "";

            ObjectId uid = new ObjectId(captainUid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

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

            if (order.CaptainId != captain.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherCaptainOrder,
                    Messages = new() { localizer["errorOtherCaptainOrder"] }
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

            string captainUid = Context.User.FindFirst(Global.Uid)?.Value ?? "";

            ObjectId uid = new ObjectId(captainUid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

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

            if (order.CaptainId != captain.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherCaptainOrder,
                    Messages = new() { localizer["errorOtherCaptainOrder"] }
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
                UserId = captain.Id,
                OrderId = order.Id,
                AccountType = AccountType.Captain,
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

            await tryNotifyUser(order.ClientId.ToString(), chatMessage);

            Expression<Func<Client, bool>> clientFilter = c => c.Id == order.ClientId && c.Token != null;

            ProjectionDefinition<Client> clientProjection = Builders<Client>.Projection
                .Include(c => c.Uid)
                .Include(c => c.Token)
                .Include(c => c.Language)
                .Include(c => c.EnableNotifications);

            var clientsRepository = serviceProvider.GetService<IDatabaseRepository<Client>>();

            Client client = await clientsRepository.GetOneAsync(clientFilter);

            if (client?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.ClientNewOrderChatMessageEvent },
                    { Notifications.Data, await JsonConvertUtils.SerializeAsync(chatMessage) },
                    { Notifications.Uid, client.Uid.ToString() }
                };

                var backgroundServiceLocalizer = serviceProvider.GetService<IStringLocalizer<BackgroundServicesResources>>();

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = backgroundServiceLocalizer["appName"],
                    EnglishTitle = backgroundServiceLocalizer["appName"],
                    ArabicMessage = string.Format(backgroundServiceLocalizer["newClientMessageAr"], captain.Name),
                    EnglishMessage = string.Format(backgroundServiceLocalizer["newClientMessageEn"], captain.Name),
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

        private async Task<bool> tryNotifyUser(string userId, OrderChatMessage message)
        {
            try
            {
                var clientsHub = serviceProvider.GetService<IHubContext<ClientsChatHub>>();

                await clientsHub.Clients.User(userId).SendAsync("NewMessage", message);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.NotifyClientChatMessage, ex, "Failed to notify client");
            }

            return false;
        }
    }
}
