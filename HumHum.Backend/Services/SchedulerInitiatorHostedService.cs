using Hangfire;
using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using StackExchange.Redis;
using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class SchedulerInitiatorHostedService : IHostedService
    {
        private readonly IStorageService storageService;
        private readonly IConfiguration configuration;
        private readonly IOptions<MongoConnectionSettings> databaseSettings;
        private readonly IRedisStorageRepository settingsRepository;
        private readonly IBranchesRepository branchesRepository;
        private readonly ICaptainsAccountsService captainsAccountsService;
        private readonly ICaptainsAvailabilityService captainsAvailabilityService;
        private readonly EssalyService essalyService;
        private readonly ILogger<SchedulerInitiatorHostedService> logger;
        private readonly TimeZoneInfo loacalTimezone;

        public SchedulerInitiatorHostedService(IStorageService storageService,
            IConfiguration configuration,
            IOptions<MongoConnectionSettings> databaseSettings,
            IRedisStorageRepository settingsRepository,
            IBranchesRepository branchesRepository,
            ICaptainsAccountsService captainsAccountsService,
            ICaptainsAvailabilityService captainsAvailabilityService,
            EssalyService essalyService,
            ILogger<SchedulerInitiatorHostedService> logger)
        {
            this.storageService = storageService;
            this.configuration = configuration;
            this.databaseSettings = databaseSettings;
            this.settingsRepository = settingsRepository;
            this.branchesRepository = branchesRepository;
            this.captainsAccountsService = captainsAccountsService;
            this.essalyService = essalyService;
            this.captainsAvailabilityService = captainsAvailabilityService;
            this.logger = logger;

            loacalTimezone = TimeZoneInfo.FindSystemTimeZoneById(Application.LocalTimeZoneIdentifier);
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            string loggingMessage = string.Format(CultureInfo.InvariantCulture, "Server Started At: {0}", DateTime.Now);

            logger.LogCritical(LoggingEvents.ServerStarted, loggingMessage);

            CultureInfo.CurrentCulture.ClearCachedData();

            BsonSerializer.RegisterSerializer(typeof(decimal), serializer: new DecimalSerializer(representation: BsonType.Decimal128));
            BsonSerializer.RegisterSerializer(typeof(decimal?), serializer: new NullableSerializer<decimal>(serializer: new DecimalSerializer(representation: BsonType.Decimal128)));

            await InstallAsync();

            BackgroundJob.Enqueue(() => branchesRepository.UpdateBranchesCitiesAsync());

            RecurringJob.AddOrUpdate(() => branchesRepository.MakeBranchesProductsAvailable(), Cron.Daily(6), loacalTimezone);

            await checkCaptainsAccountsAsync();

            checkCaptainsAvailabilityAsync();

            BackgroundJob.Enqueue(() => essalyService.SendClientsToEssaly());
        }

        private async Task checkCaptainsAccountsAsync()
        {
            bool isAutomaticCaptainsAccountsClosingActive = (bool)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.ActivateAutomaticCaptainsAccountsClosing), false);

            if (!isAutomaticCaptainsAccountsClosingActive)
            {
                RecurringJobUtils.DeleteRecurringJob(Application.CaptainsAccountsJobId, logger);

                return;
            }

            DayOfWeek? closingDayOfWeek = (DayOfWeek?)(int?)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.CaptainsAccountsClosingDayOfWeek), RedisValue.Null);

            if (closingDayOfWeek == null)
            {
                RecurringJobUtils.DeleteRecurringJob(Const.Application.CaptainsAccountsJobId, logger);

                return;
            }

            DateTime? closingTime = await settingsRepository.GetDateTimeAsync(nameof(SettingsViewModel.CaptainsAccountsClosingTime));

            if (closingTime == null)
            {
                RecurringJobUtils.DeleteRecurringJob(Application.CaptainsAccountsJobId, logger);

                return;
            }

            string cronExpression = Cron.Weekly(closingDayOfWeek.Value, closingTime.Value.Hour, closingTime.Value.Minute);

            RecurringJob.AddOrUpdate(Application.CaptainsAccountsJobId, () => captainsAccountsService.CheckCaptainsAccountsAsync(), cronExpression, loacalTimezone);
        }

        private void checkCaptainsAvailabilityAsync()
        {
            string cronExpression = Cron.HourInterval(12);

            RecurringJob.AddOrUpdate(Application.CaptainsAvailabilityJobId, () => captainsAvailabilityService.CheckAvailability(), cronExpression);
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            string message = string.Format(CultureInfo.InvariantCulture, "Server major shutdown! at {0}", DateTime.Now);

            logger.LogCritical(LoggingEvents.ServerShutdown, message);

            return Task.CompletedTask;
        }

        public async Task InstallAsync()
        {
            bool initializeDatabase = configuration.GetValue("InitializeDatabase", true);

            if (initializeDatabase)
            {
                var mongoDatabase = new MongoDatabaseRepository(settingsOptions: databaseSettings, logger: logger);

                //string query = QueriesTest.GetStoresWithNoEmployee(mongoDatabase);

                string rootPassword = configuration["ROOT_PASSWORD"];
                string rootName = configuration["ROOT_NAME"];
                string rootMobileNumber = configuration["ROOT_MOBILE_NUMBER"];
                string rootEmail = configuration["ROOT_EMAIL"];

                Admin admin = new Admin()
                {
                    MobileNumber = rootMobileNumber,
                    Email = rootEmail,
                    Name = rootName
                };

                var passwordHasher = new PasswordHasher<Admin>();

                admin.Password = passwordHasher.HashPassword(admin, rootPassword);

                await mongoDatabase.InstallAsync(admin);
            }

            bool initializeStorage = configuration.GetValue("InitializeStorage", true);

            if (initializeStorage)
            {
                await storageService.InitializeContainersAsync();
            }
        }
    }
}
