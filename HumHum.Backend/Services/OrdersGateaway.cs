using Hangfire;
using HumHum.Backend.Interfaces;
using HumHum.Backend.ViewModels.Admins;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using System;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class OrdersGateaway : IOrdersGateaway
    {
        private readonly IRedisStorageRepository settingsRepository;
        private readonly IOrdersDispatcher ordersDispatcher;
        private readonly GrubtechApiService grubtechApiService;
        private readonly ILogger<OrdersGateaway> logger;

        public OrdersGateaway(IRedisStorageRepository settingsRepository, IOrdersDispatcher ordersDispatcher, GrubtechApiService grubtechApiService, ILogger<OrdersGateaway> logger)
        {
            this.settingsRepository = settingsRepository;
            this.ordersDispatcher = ordersDispatcher;
            this.grubtechApiService = grubtechApiService;
            this.logger = logger;
        }

        public async Task DispatchOrderAsync(ObjectId orderId)
        {
            /*            IDictionary<StackExchange.Redis.RedisKey, StackExchange.Redis.RedisValue> settingsValues = await settingsRepository
                            .GetRedisValuesAsync(nameof(SettingsViewModel.CaptainsResponseTimeout),
                                nameof(SettingsViewModel.OrderRetriesTimeInterval));

                        int captainsResponseTimeout = (int)settingsValues[nameof(SettingsViewModel.CaptainsResponseTimeout)].GetValueOrDefault(20);

                        int orderRetriesTimeInterval = (int)settingsValues[nameof(SettingsViewModel.OrderRetriesTimeInterval)].GetValueOrDefault(10);

                        int dispatchingInterval = captainsResponseTimeout + orderRetriesTimeInterval;

                        string cron = CronUtils.ConvertFromPeriodRecurrence(TimeSpan.FromSeconds(dispatchingInterval));

                        RecurringJobUtils.AddOrUpdateThenTrigger(orderId.ToString(),
                                            () => ordersDispatcher.DispatchOrderAsync(orderId),
                                            cron, logger, TimeZoneInfo.Local);*/

            int dispatchingTimeout = (int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.OrderDispatchingTimeout), 15);

            BackgroundJob.Enqueue(() => ordersDispatcher.DispatchOrderAsync(orderId));

            BackgroundJob.Schedule(() => ordersDispatcher.CancelOrderDispatchingAsync(orderId), TimeSpan.FromMinutes(dispatchingTimeout));
        }

        public void SendOrderToGrubtech(ObjectId orderId, string grubtechBranchId)
        {
            BackgroundJob.Enqueue(() => grubtechApiService.CreateOrder(orderId, grubtechBranchId));

            BackgroundJob.Schedule(() => ordersDispatcher.CheckGrubtechOrderStatusAsync(orderId), TimeSpan.FromMinutes(3));
        }
    }
}
