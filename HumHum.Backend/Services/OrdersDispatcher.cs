using Hangfire;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Shared.Captains;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class OrdersDispatcher : IOrdersDispatcher
    {
        private readonly IServiceProvider serviceProvider;
        private readonly IDatabaseRepository<Order> ordersRepository;
        private readonly IDatabaseRepository<Captain> captainsRepository;
        private readonly IOrdersTransactionalRepository ordersTransactionalRepository;
        private readonly IRedisStorageRepository settingsRepository;
        private readonly INotificationStorageService notificationStorage;
        private readonly INotificationService notificationService;
        private readonly IStringLocalizer<BackgroundServicesResources> backgroundServiceLocalizer;
        private readonly ILogger<OrdersDispatcher> logger;

        public OrdersDispatcher(IServiceProvider serviceProvider,
            IDatabaseRepository<Order> ordersRepository,
            IDatabaseRepository<Captain> captainsRepository,
            IOrdersTransactionalRepository ordersTransactionalRepository,
            IRedisStorageRepository settingsRepository,
            INotificationStorageService notificationStorage,
            INotificationService notificationService,
            IStringLocalizer<BackgroundServicesResources> localizer,
            ILogger<OrdersDispatcher> logger)
        {
            this.serviceProvider = serviceProvider;
            this.ordersRepository = ordersRepository;
            this.captainsRepository = captainsRepository;
            this.ordersTransactionalRepository = ordersTransactionalRepository;
            this.settingsRepository = settingsRepository;
            this.notificationStorage = notificationStorage;
            this.notificationService = notificationService;
            this.backgroundServiceLocalizer = localizer;
            this.logger = logger;
        }

        [AutomaticRetry(Attempts = 0)]
        public async Task DispatchOrderAsync(ObjectId orderId)
        {
            int orderRetriesTimeInterval = 10;

            try
            {
                Expression<Func<Order, bool>> orderFilter = o => o.Id == orderId;

                ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                    .Include(o => o.ClientId)
                    .Include(o => o.CaptainId)
                    .Include(o => o.EmployeeId)
                    .Include(o => o.CaptainPayment)
                    .Include(o => o.Distance)
                    .Include(o => o.PickUpLocation)
                    .Include(o => o.DropOffLocation)
                    .Include(o => o.OrderStatus)
                    .Include(o => o.PaymentMethod);

                Order order = await ordersRepository.GetOneAsync(orderFilter);

                if (order == null || order.CaptainId != null || order.OrderStatus != OrderStatus.Confirmed)
                {
                    //Cant' find request, or the request accepted by a driver or the user canceled therefore stop the dispatching
                    return;
                }

                order.OrderDispatch ??= new OrderDispatch();

                StackExchange.Redis.RedisKey[] keys = new StackExchange.Redis.RedisKey[]
                {
                    nameof(SettingsViewModel.DispatchingRetries),
                    nameof(SettingsViewModel.OrderRetriesTimeInterval),
                    nameof(SettingsViewModel.CaptainsResponseTimeout),
                    nameof(SettingsViewModel.CaptainsDispatchingDistance),
                    nameof(SettingsViewModel.CaptainsDispatchingDistanceIncrease),
                    nameof(SettingsViewModel.CaptainFeesLimit),
                    nameof(SettingsViewModel.CaptainLastLocationUpdateLimit),
                };

                IDictionary<StackExchange.Redis.RedisKey, StackExchange.Redis.RedisValue> settingsValues = await settingsRepository
                    .GetRedisValuesAsync(keys);

                int dispatchingRetries = (int)settingsValues[nameof(SettingsViewModel.DispatchingRetries)].GetValueOrDefault(3);

                orderRetriesTimeInterval = (int)settingsValues[nameof(SettingsViewModel.OrderRetriesTimeInterval)].GetValueOrDefault(10);

                int captainsResponseTimeout = (int)settingsValues[nameof(SettingsViewModel.CaptainsResponseTimeout)].GetValueOrDefault(20);

                int captainsDistance = (int)settingsValues[nameof(SettingsViewModel.CaptainsDispatchingDistance)].GetValueOrDefault(1000);

                int searchDistanceIncrease = (int)settingsValues[nameof(SettingsViewModel.CaptainsDispatchingDistanceIncrease)].GetValueOrDefault(0);

                decimal captainFeesLimit = settingsValues[nameof(SettingsViewModel.CaptainFeesLimit)].GetDecimalValueOrDefault(50M);
                captainFeesLimit = -1M * Math.Abs(captainFeesLimit);

                int captainLastLocationUpdateLimit = (int)settingsValues[nameof(SettingsViewModel.CaptainLastLocationUpdateLimit)].GetValueOrDefault(30);

                if (order.OrderDispatch.DispatchCount >= dispatchingRetries)
                {
                    //We hit the dispatching retries limit notify using telegram bot
                    await NotifyUsingTelegram(order);

                    return;
                }

                int totalSearchDistance = captainsDistance + (order.OrderDispatch.DispatchCount * searchDistanceIncrease);

                //Increase the retries count, and save to database
                ++order.OrderDispatch.DispatchCount;

                //Send to captains with salary first
                (bool? sendResult, List<CaptainDispatchInfo> selectedCaptains) sendResult = await sendOrderToFreeCaptains(order, totalSearchDistance, captainFeesLimit,
                    captainsResponseTimeout, captainLastLocationUpdateLimit, true);

                if (sendResult.sendResult == null)
                {
                    await SaveOrderToDatabase(order, sendResult.selectedCaptains ?? new List<CaptainDispatchInfo>());

                    await ContinueOrderDispatching(orderId, orderRetriesTimeInterval);

                    return;
                }
                else if (sendResult.sendResult == true)
                {
                    return;
                }

                //Send to captains without salary
                sendResult = await sendOrderToFreeCaptains(order, totalSearchDistance, captainFeesLimit, captainsResponseTimeout, captainLastLocationUpdateLimit, false);

                if (sendResult.sendResult == null)
                {
                    await SaveOrderToDatabase(order, sendResult.selectedCaptains ?? new List<CaptainDispatchInfo>());

                    await ContinueOrderDispatching(orderId, orderRetriesTimeInterval);

                    return;
                }
                else if (sendResult.sendResult == true)
                {
                    return;
                }

                //Finally send to alternative captains
                sendResult = await sendOrderToAlternativeCaptains(order, captainFeesLimit, captainsResponseTimeout, captainLastLocationUpdateLimit);

                if (sendResult.sendResult == null || sendResult.sendResult == false)
                {
                    await SaveOrderToDatabase(order, sendResult.selectedCaptains ?? new List<CaptainDispatchInfo>());

                    await ContinueOrderDispatching(orderId, orderRetriesTimeInterval);

                    return;
                }
                else
                {
                    return;
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DispatchOrder, ex, "Failed to dispatch order to captains");
            }

            try
            {
                await ContinueOrderDispatching(orderId, orderRetriesTimeInterval);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DispatchOrder, ex, "Failed to continue order dispatching");
            }
        }

        private async Task<(bool? sendResult, List<CaptainDispatchInfo> selectedCaptains)> sendOrderToFreeCaptains(Order order, int totalSearchDistance,
            decimal captainFeesLimit, int captainsResponseTimeout, int captainLastLocationUpdateLimit, bool hasSalary)
        {
            FilterDefinition<Captain> captainsFilter = getCaptainsFilters(order, totalSearchDistance, captainFeesLimit, captainLastLocationUpdateLimit, hasSalary);

            ProjectionDefinition<Captain, CaptainDispatchInfo> driversProjection = Builders<Captain>.Projection.As<CaptainDispatchInfo>();

            List<CaptainDispatchInfo> selectedCaptains = await captainsRepository.GetManyAsAsync(captainsFilter, driversProjection);

            selectedCaptains.RemoveAll(selectedCaptain => order.OrderDispatch.Captains.Any(c => c.Id == selectedCaptain.Id));

            if (!selectedCaptains.Any())
            {
                return (false, null);
            }

            DatabaseOperationResult operationResult = await SaveOrderToDatabase(order, selectedCaptains);

            if (!operationResult.Result || !operationResult.IsModified)
            {
                return (null, null);
            }

            bool sendResult = await sendOrderToCaptains(order, selectedCaptains, captainsResponseTimeout);

            return (sendResult, selectedCaptains);
        }

        private async Task<(bool? sendResult, List<CaptainDispatchInfo> selectedCaptains)> sendOrderToAlternativeCaptains(Order order, decimal captainFeesLimit,
            int captainsResponseTimeout, int captainLastLocationUpdateLimit)
        {
            List<CaptainDispatchInfo> selectedCaptains = await getAlternativeCaptainsFilter(order, captainFeesLimit, captainLastLocationUpdateLimit);

            selectedCaptains.RemoveAll(selectedCaptain => order.OrderDispatch.Captains.Any(c => c.Id == selectedCaptain.Id));

            if (!selectedCaptains.Any())
            {
                return (false, null);
            }

            DatabaseOperationResult operationResult = await SaveOrderToDatabase(order, selectedCaptains);

            if (!operationResult.Result || !operationResult.IsModified)
            {
                return (null, null);
            }

            bool sendResult = await sendOrderToCaptains(order, selectedCaptains, captainsResponseTimeout);

            return (sendResult, selectedCaptains);
        }

        private FilterDefinition<Captain> getCaptainsFilters(Order order, int totalSearchDistance, decimal captainFeesLimit, int captainLastLocationUpdateLimit, bool hasSalary)
        {
            FilterDefinition<Captain> availableDriversFilter;

            if (hasSalary)
            {
                availableDriversFilter = Builders<Captain>
                                .Filter.Where(c => c.Availability && c.AccountStatus == AccountStatus.Active
                                    && c.CurrentOrders.Count == 0 && c.EnableNotifications
                                    && !c.IsFreezed
                                    && c.HasSalary);
            }
            else
            {
                bool highRiskOrder = order.EmployeeId != null && (order.PaymentMethod == null || order.PaymentMethod == PaymentMethod.Cash);

                if (highRiskOrder)
                {
                    availableDriversFilter = Builders<Captain>
                                    .Filter.Where(c => c.Availability && c.AccountStatus == AccountStatus.Active
                                        && c.CurrentOrders.Count == 0 && c.EnableNotifications
                                        && !c.IsFreezed && c.Wallet > captainFeesLimit
                                        && !c.HasSalary && c.CompanyId != null);
                }
                else
                {
                    availableDriversFilter = Builders<Captain>
                                    .Filter.Where(c => c.Availability && c.AccountStatus == AccountStatus.Active
                                        && c.CurrentOrders.Count == 0 && c.EnableNotifications
                                        && !c.IsFreezed && c.Wallet > captainFeesLimit
                                        && !c.HasSalary);
                }
            }

            DateTime lastLocationTime = DateTime.UtcNow - TimeSpan.FromMinutes(captainLastLocationUpdateLimit);

            FilterDefinition<Captain> lastLocationTimeFilter = Builders<Captain>.Filter
                .Gte(c => c.LastLocationUpdate, lastLocationTime);

            FilterDefinition<Captain> nearDriversFilter = Builders<Captain>.Filter
                .Near(d => d.Location, order.PickUpLocation.Location, totalSearchDistance);

            FilterDefinition<Captain> captainsFilter;

            List<ObjectId> rejectedCaptains = order.OrderDispatch.Responses.Where(c => c.CaptainAction == CaptainOrderAction.Reject).Select(c => c.CaptainId).ToList();

            if (rejectedCaptains.Any())
            {
                FilterDefinition<Captain> rejectedCaptainsFilter = Builders<Captain>.Filter.Nin(c => c.Id, rejectedCaptains);

                captainsFilter = availableDriversFilter & rejectedCaptainsFilter & lastLocationTimeFilter & nearDriversFilter;
            }
            else
            {
                captainsFilter = availableDriversFilter & lastLocationTimeFilter & nearDriversFilter;
            }

            return captainsFilter;
        }

        private async Task<List<CaptainDispatchInfo>> getAlternativeCaptainsFilter(Order order, decimal captainFeesLimit, int captainLastLocationUpdateLimit)
        {
            bool highRiskOrder = order.EmployeeId != null && (order.PaymentMethod == null || order.PaymentMethod == PaymentMethod.Cash);

            FilterDefinition<Captain> alternativesDriversFilter;

            if (highRiskOrder)
            {
                alternativesDriversFilter = Builders<Captain>
                    .Filter.Where(c => c.Availability && c.AccountStatus == AccountStatus.Active
                        && c.CurrentOrders.Count == 1 && c.EnableNotifications
                        && !c.IsFreezed && (c.HasSalary || c.Wallet > captainFeesLimit)
                        && (c.HasSalary || c.CompanyId != null));
            }
            else
            {
                alternativesDriversFilter = Builders<Captain>
                    .Filter.Where(c => c.Availability && c.AccountStatus == AccountStatus.Active
                        && c.CurrentOrders.Count == 1 && c.EnableNotifications
                        && !c.IsFreezed && (c.HasSalary || c.Wallet > captainFeesLimit));
            }

            List<ObjectId> rejectedCaptains = order.OrderDispatch.Responses.Where(c => c.CaptainAction == CaptainOrderAction.Reject).Select(c => c.CaptainId).ToList();

            if (rejectedCaptains.Any())
            {
                FilterDefinition<Captain> rejectedCaptainsFilter = Builders<Captain>.Filter.Nin(c => c.Id, rejectedCaptains);

                alternativesDriversFilter &= rejectedCaptainsFilter;
            }

            DateTime lastLocationTime = DateTime.UtcNow - TimeSpan.FromMinutes(captainLastLocationUpdateLimit);

            FilterDefinition<Captain> lastLocationTimeFilter = Builders<Captain>.Filter
                .Gte(c => c.LastLocationUpdate, lastLocationTime);

            alternativesDriversFilter &= lastLocationTimeFilter;

            Expression<Func<Captain, object>> captainOrdersIdsKey = o => o.CurrentOrders;

            Expression<Func<Order, object>> orderIdField = o => o.Id;

            Expression<Func<AlternativeCaptain, object>> resultField = c => c.Orders;

            Expression<Func<AlternativeCaptain, AlternativeCaptain>> projection = c => new AlternativeCaptain()
            {
                Id = c.Id,
                CurrentOrders = c.CurrentOrders,
                Orders = c.Orders,
                Uid = c.Uid
            };

            MongoDatabaseRepository repository = captainsRepository.GetRepository();

            List<AlternativeCaptain> alternativeCaptains = await repository
                .Captains
                .Aggregate()
                .Match(alternativesDriversFilter)
                .Lookup(repository.Database.GetCollection<Order>(), captainOrdersIdsKey, orderIdField, resultField)
                .ToListAsync();

            if (!alternativeCaptains.Any())
            {
                return new List<CaptainDispatchInfo>();
            }

            IDictionary<StackExchange.Redis.RedisKey, StackExchange.Redis.RedisValue> settingsValues = await settingsRepository
                .GetRedisValuesAsync(nameof(SettingsViewModel.NearbyPickUpSearchDistance),
                    nameof(SettingsViewModel.NearbyDropOffSearchDistance));

            int nearbyPickUpSearchDistance = (int)settingsValues[nameof(SettingsViewModel.NearbyPickUpSearchDistance)].GetValueOrDefault(500);

            int nearbyDropOffSearchDistance = (int)settingsValues[nameof(SettingsViewModel.NearbyDropOffSearchDistance)].GetValueOrDefault(1000);

            CaptainOrder secondOrder = new CaptainOrder()
            {
                Id = order.Id,
                PickUpLocation = order.PickUpLocation,
                DropOffLocation = order.DropOffLocation,
                OrderStatus = order.OrderStatus
            };

            List<CaptainDispatchInfo> captains = (await Task.Run(() =>
            {
                return alternativeCaptains.Where(c =>
                {
                    CaptainOrder firstOrder = c.Orders.FirstOrDefault();

                    return GeoUtils.IsQualifiedAlternativeCaptain(firstOrder, secondOrder, nearbyPickUpSearchDistance, nearbyDropOffSearchDistance, logger);
                }).Select(c => new CaptainDispatchInfo()
                {
                    Id = c.Id,
                    Token = c.Token,
                    Uid = c.Uid,
                    Language = c.Language,
                    EnableNotifications = c.EnableNotifications,
                    CurrentDispatchCount = order.OrderDispatch.DispatchCount,
                    Location = c.Location,
                    LastLocationUpdate = c.LastLocationUpdate
                });
            })).ToList();

            return captains;
        }

        private async Task<bool> sendOrderToCaptains(Order order, List<CaptainDispatchInfo> selectedCaptains, int captainsResponseTimeout)
        {
            IRedisDatabaseRepository redis = serviceProvider.GetService<IRedisDatabaseRepository>();

            Expression<Func<Order, bool>> orderFilter = o => o.Id == order.Id;

            sendNotificationToCaptains(order, selectedCaptains);

            await Task.Delay(captainsResponseTimeout * 1000);

            order = await ordersRepository.GetOneAsync(orderFilter);

            if (order == null || order.CaptainId != null || order.OrderStatus != OrderStatus.Confirmed)
            {
                //Cant' find request, or the request accepted by a captain or the user canceled therefore stop the dispatching
                return true;
            }

            List<CaptainOrderResponse> captainsResponses = new List<CaptainOrderResponse>();

            foreach (CaptainDispatchInfo captain in selectedCaptains)
            {
                //Check if there is a response from the captain
                CaptainOrderResponse response = order.OrderDispatch.Responses.Where(c => c.Id == captain.Id && c.CaptainAction != CaptainOrderAction.Ignore).FirstOrDefault();

                if (response == null)
                {
                    //The captain ignored the order
                    response = new CaptainOrderResponse()
                    {
                        Id = ObjectId.GenerateNewId(),
                        CaptainId = captain.Id,
                        CaptainAction = CaptainOrderAction.Ignore,
                        ResponseTime = DateTime.UtcNow
                    };

                    captainsResponses.Add(response);
                }
            }

            UpdateDefinition<Order> captainResponseUpdate = Builders<Order>.Update.AddToSetEach(o => o.OrderDispatch.Responses, captainsResponses);

            await ordersRepository.UpdateOneAsync(orderFilter, captainResponseUpdate);

            return false;
        }

        private bool sendNotificationToCaptains(Order order, List<CaptainDispatchInfo> captains)
        {
            try
            {
                DateTime utcNow = DateTime.UtcNow;

                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.NewOrderEvent },
                    { Parameters.OrderId, order.Id.ToString() },
                    { Parameters.SendTime, utcNow.ToString("o", CultureInfo.InvariantCulture) },
                };

                double distanceInKms = order.Distance / 1000;

                string newOrderMessageAr = string.Format(backgroundServiceLocalizer["newOrderWithDetailsAr"], order.PickUpLocation.Name, order.CaptainPayment, backgroundServiceLocalizer["currencySymbolAr"], distanceInKms, backgroundServiceLocalizer["kilometerAr"]);

                string newOrderMessageEn = string.Format(backgroundServiceLocalizer["newOrderWithDetailsEn"], order.PickUpLocation.Name, order.CaptainPayment, backgroundServiceLocalizer["currencySymbolEn"], distanceInKms, backgroundServiceLocalizer["kilometerEn"]);

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = backgroundServiceLocalizer["appName"],
                    EnglishTitle = backgroundServiceLocalizer["appName"],
                    ArabicMessage = newOrderMessageAr,
                    EnglishMessage = newOrderMessageEn,
                    Data = dataPayload,
                    IsRead = false,
                    Time = utcNow
                };

                BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptains(captains.Select(c => c.Id).ToList(), appNotification));

                NotificationPayload arabicNotificationPayload = new NotificationPayload()
                {
                    Title = appNotification.ArabicTitle,
                    Body = appNotification.ArabicMessage,
                    Sound = Notifications.SoundFileName
                };

                NotificationPayload englishNotificationPayload = new NotificationPayload()
                {
                    Title = appNotification.EnglishTitle,
                    Body = appNotification.EnglishMessage,
                    Sound = Notifications.SoundFileName
                };

                List<string> captainsArabicTokens = new List<string>();
                List<string> captainsEnglishTokens = new List<string>();

                foreach (CaptainDispatchInfo c in captains)
                {
                    if (string.IsNullOrWhiteSpace(c.Token))
                    {
                        continue;
                    }

                    if (c.Language == Application.EnglishLanguage)
                    {
                        captainsEnglishTokens.Add(c.Token);
                    }
                    else
                    {
                        captainsArabicTokens.Add(c.Token);
                    }
                }

                BackgroundJob.Enqueue(() => notificationService.NotifyCaptainsAsync(arabicNotificationPayload, dataPayload, captainsArabicTokens, null, null));

                BackgroundJob.Enqueue(() => notificationService.NotifyCaptainsAsync(englishNotificationPayload, dataPayload, captainsEnglishTokens, null, null));

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DispatchOrder, ex, "Failed to send order to captains");
            }

            return false;
        }

        private async Task<DatabaseOperationResult> SaveOrderToDatabase(Order order, List<CaptainDispatchInfo> selectedCaptains)
        {
            Expression<Func<Order, bool>> orderUpdateFilter = o => o.Id == order.Id && o.OrderStatus == OrderStatus.Confirmed;

            DateTime sentTime = DateTime.UtcNow;

            selectedCaptains.ForEach(c =>
            {
                c.CurrentDispatchCount = order.OrderDispatch.DispatchCount;
                c.SentTime = sentTime;
            });

            order.OrderDispatch.Captains.AddRange(selectedCaptains);

            order.OrderDispatch.Captains = order.OrderDispatch.Captains.DistinctBy(sc => sc.Id).ToList();

            UpdateDefinition<Order> orderDispatchUpdate = Builders<Order>.Update
                .Set(o => o.OrderDispatch, order.OrderDispatch);

            DatabaseOperationResult operationResult = await ordersRepository.UpdateOneAsync(orderUpdateFilter, orderDispatchUpdate);

            return operationResult;
        }

        [AutomaticRetry(Attempts = 0)]
        public async Task CancelOrderDispatchingAsync(ObjectId orderId)
        {
            //No captains found and we already exceeded the maximum count, cancel the dispatching job, clear data in the database
            FilterDefinition<Order> filter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

            Order order = await ordersRepository.GetOneAsync(filter);

            if (order?.OrderStatus != OrderStatus.Confirmed)
            {
                //The order is either accepted by a captain, cancelled or deleted
                return;
            }

            filter = Builders<Order>.Filter.Where(o => o.Id == orderId && o.OrderStatus == OrderStatus.Confirmed);

            UpdateDefinition<Order> update = Builders<Order>.Update
                .Set(o => o.OrderStatus, OrderStatus.NoCaptainsFound);

            DatabaseOperationResult operationResult = await ordersTransactionalRepository.NoCaptainFound(order);

            if (operationResult.Result && operationResult.IsModified)
            {
                if (order.OrdersReceivingPlatform == BranchOrdersReceivingPlatform.Grubtech)
                {
                    GrubtechApiService grubtechApiService = serviceProvider.GetService<GrubtechApiService>();

                    OrderCancellation cancellation = new OrderCancellation()
                    {
                        CancellationReason = null,
                        OtherCancellationReason = backgroundServiceLocalizer["noCaptainFoundAr"],
                        CancellationTime = DateTime.UtcNow
                    };

                    BackgroundJob.Enqueue(() => grubtechApiService.CancelOrder(order.Id, cancellation));
                }

                bool hasRefund = order.PaymentMethod != null && order.PaymentMethod != PaymentMethod.Cash;

                if (hasRefund)
                {
                    string refundJobId = $"refund_{order.Id}";

                    IClientRefundService refundService = serviceProvider.GetService<IClientRefundService>();

                    RecurringJobUtils.AddOrUpdateThenTrigger(refundJobId, () => refundService.RefundClientAsync(order.Id.ToString()), Cron.MinuteInterval(3), logger, TimeZoneInfo.Local);
                }

                FilterDefinition<Client> clientFilter = Builders<Client>.Filter.Eq(c => c.Id, order.ClientId);

                ProjectionDefinition<Client> clientProjection = Builders<Client>.Projection
                    .Include(c => c.Uid)
                    .Include(c => c.Token)
                    .Include(c => c.Language)
                    .Include(c => c.EnableNotifications);

                IDatabaseRepository<Client> repository = serviceProvider.GetService<IDatabaseRepository<Client>>();

                Client client = await repository.GetOneAsync(clientFilter, clientProjection);

                if (client?.EnableNotifications == true)
                {
                    Dictionary<string, string> dataPayload = new Dictionary<string, string>
                    {
                        { Notifications.Event, Notifications.NoCaptainsFoundEvent },
                        { Notifications.Data, order.Id.ToString() },
                        { Notifications.Uid, client.Uid.ToString() }
                    };

                    string message;

                    if (hasRefund)
                    {
                        message = "noCaptainsFoundWithRefund";
                    }
                    else
                    {
                        message = "noCaptainsFound";
                    }

                    AppNotification appNotification = new AppNotification()
                    {
                        ArabicTitle = backgroundServiceLocalizer["appName"],
                        EnglishTitle = backgroundServiceLocalizer["appName"],
                        ArabicMessage = backgroundServiceLocalizer[$"{message}Ar"],
                        EnglishMessage = backgroundServiceLocalizer[$"{message}En"],
                        Link = null,
                        Data = dataPayload,
                        IsRead = false,
                        Time = DateTime.UtcNow
                    };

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

                        await notificationService.NotifyClientAsync(notificationPayload, dataPayload, client.Token);
                    }
                }

                if (!order.OrderDispatch.Captains.Any())
                {
                    return;
                }

                //Hide order from captains
                Dictionary<string, string> captainsDataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.NoCaptainsFoundEvent },
                    { Notifications.Data, order.Id.ToString() },
                };

                List<string> captains = order.OrderDispatch.Captains.Select(c => c.Token).ToList();

                BackgroundJob.Enqueue(() => notificationService.NotifyCaptainsAsync(null, captainsDataPayload, captains, null, null));
            }
        }

        [AutomaticRetry(Attempts = 0)]
        public async Task CheckGrubtechOrderStatusAsync(ObjectId orderId)
        {
            try
            {
                Expression<Func<Order, bool>> filter = o => o.Id == orderId;

                Order order = await ordersRepository.GetOneAsync(filter);

                if (order?.BranchOrderStatus != BranchOrderStatus.NotSent || order?.BranchOrderStatus != BranchOrderStatus.Sent)
                {
                    //The order is either accepted, rejected or cancelled, no need for further actions
                    return;
                }

                string cancellationReason = $"{backgroundServiceLocalizer["storeDidNotReceiveGrubtechOrderAr"]} {Environment.NewLine} {backgroundServiceLocalizer["storeDidNotReceiveGrubtechOrderEn"]}";

                OrderCancellation orderCancellation = new OrderCancellation()
                {
                    CancellationReason = null,
                    OtherCancellationReason = cancellationReason,
                    CancellationTime = DateTime.UtcNow
                };

                bool isCancelled = await CancelGrubtechOrder(order, orderCancellation, BranchOrderStatus.NotReceived);

                if (!isCancelled)
                {
                    throw new Exception($"Failed to cancel grubtech order, order id {orderId}");
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DispatchOrder, ex, "Failed to check grubtech order status, order id {0}", orderId);
            }
        }

        public async Task<bool> CancelGrubtechOrder(Order order, OrderCancellation orderCancellation, BranchOrderStatus branchOrderStatus)
        {
            try
            {
                FilterDefinition<Order> filter = Builders<Order>.Filter.Where(o => o.Id == order.Id && o.BranchOrderStatus != BranchOrderStatus.Accepted && o.BranchOrderStatus != BranchOrderStatus.Rejected);

                UpdateDefinition<Order> update = Builders<Order>.Update
                    .Set(o => o.OrderStatus, OrderStatus.CanceledByClient)
                    .Set(o => o.OrderCancellation, orderCancellation)
                    .Set(o => o.BranchOrderStatus, branchOrderStatus);

                DatabaseOperationResult operationResult = await ordersRepository.UpdateOneAsync(filter, update);

                if (operationResult.Result && operationResult.IsModified)
                {
                    bool hasRefund = order.PaymentMethod != null && order.PaymentMethod != PaymentMethod.Cash;

                    if (hasRefund)
                    {
                        string refundJobId = $"refund_{order.Id}";

                        IClientRefundService refundService = serviceProvider.GetService<IClientRefundService>();

                        RecurringJobUtils.AddOrUpdateThenTrigger(refundJobId, () => refundService.RefundClientAsync(order.Id.ToString()), Cron.MinuteInterval(3), logger, TimeZoneInfo.Local);
                    }

                    Expression<Func<Client, bool>> clientFilter = c => c.Id == order.ClientId;

                    ProjectionDefinition<Client> clientProjection = Builders<Client>.Projection
                        .Include(c => c.Uid)
                        .Include(c => c.Token)
                        .Include(c => c.Language)
                        .Include(c => c.EnableNotifications);

                    IDatabaseRepository<Client> repository = serviceProvider.GetService<IDatabaseRepository<Client>>();

                    Client client = await repository.GetOneAsync(clientFilter, clientProjection);

                    if (client?.EnableNotifications == true)
                    {
                        Dictionary<string, string> dataPayload = new Dictionary<string, string>
                        {
                            { Notifications.Event, Notifications.NoCaptainsFoundEvent },
                            { Notifications.Data, order.Id.ToString() },
                            { Notifications.Uid, client.Uid.ToString() }
                        };

                        string message;

                        if (hasRefund)
                        {
                            message = branchOrderStatus == BranchOrderStatus.Cancelled ? "storeCancelledOrderWithRefund" : "storeRejectedOrderWithRefund";
                        }
                        else
                        {
                            message = branchOrderStatus == BranchOrderStatus.Cancelled ? "storeCancelledOrder" : "storeRejectedOrder";
                        }

                        AppNotification appNotification = new AppNotification()
                        {
                            ArabicTitle = backgroundServiceLocalizer["appName"],
                            EnglishTitle = backgroundServiceLocalizer["appName"],
                            ArabicMessage = backgroundServiceLocalizer[$"{message}Ar"],
                            EnglishMessage = backgroundServiceLocalizer[$"{message}En"],
                            Link = null,
                            Data = dataPayload,
                            IsRead = false,
                            Time = DateTime.UtcNow
                        };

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

                            await notificationService.NotifyClientAsync(notificationPayload, dataPayload, client.Token);
                        }
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DispatchOrder, ex, "Failed to cancel grubtech order with id {0} to order status {1}", order.Id, branchOrderStatus.ToString());
            }

            return false;
        }

        private async Task ContinueOrderDispatching(ObjectId orderId, int orderRetriesTimeInterval)
        {
            await Task.Delay(orderRetriesTimeInterval * 1000);

            IOrdersDispatcher ordersDispatcher = serviceProvider.GetService<IOrdersDispatcher>();

            BackgroundJob.Enqueue(() => ordersDispatcher.DispatchOrderAsync(orderId));
        }

        private async Task<bool> NotifyUsingTelegram(Order order)
        {
            Expression<Func<Client, bool>> clientFilter = c => c.Id == order.ClientId;

            ProjectionDefinition<Client> clientProjection = Builders<Client>.Projection
                .Include(c => c.Name)
                .Include(c => c.MobileNumber);

            IDatabaseRepository<Client> repository = serviceProvider.GetService<IDatabaseRepository<Client>>();

            Client client = await repository.GetOneAsync(clientFilter, clientProjection);

            TelegramApiService telegramApi = serviceProvider.GetService<TelegramApiService>();

            return await telegramApi.NotifyNewOrder(order, client);
        }
    }
}
