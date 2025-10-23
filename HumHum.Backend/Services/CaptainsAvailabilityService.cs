using Hangfire;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class CaptainsAvailabilityService : ICaptainsAvailabilityService
    {
        private readonly MongoDatabaseRepository repository;
        private readonly INotificationStorageService notificationStorage;
        private readonly INotificationService notificationService;
        private readonly IStringLocalizer<BackgroundServicesResources> localizer;
        private readonly ILogger<CaptainsAvailabilityService> logger;

        public CaptainsAvailabilityService(IOptions<MongoConnectionSettings> settings,
            INotificationStorageService notificationStorage,
            INotificationService notificationService,
            IStringLocalizer<BackgroundServicesResources> localizer,
            ILogger<CaptainsAvailabilityService> logger)
        {
            this.notificationStorage = notificationStorage;
            this.notificationService = notificationService;
            this.localizer = localizer;
            this.logger = logger;

            repository = new MongoDatabaseRepository(settingsOptions: settings, logger: logger);
        }

        public async Task CheckAvailability()
        {
            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                DateTime dayAgo = DateTime.UtcNow - TimeSpan.FromHours(24);

                FilterDefinition<Captain> filter = Builders<Captain>.Filter
                    .Where(c => c.Availability && c.CurrentOrders.Count == 0 && c.LastLocationUpdate < dayAgo);

                ProjectionDefinition<Captain, AccountNotificationInfo> projection = Builders<Captain>.Projection.As<AccountNotificationInfo>();

                List<AccountNotificationInfo> captains = await repository.Captains.Find(session, filter)
                    .Project(projection).ToListAsync();

                if (captains.Count < 1)
                {
                    return;
                }

                filter &= Builders<Captain>.Filter.In(c => c.Id, captains.Select(c => c.Id));

                UpdateDefinition<Captain> update = Builders<Captain>.Update.Set(c => c.Availability, false);

                await repository.Captains.UpdateManyAsync(session, filter, update);

                await session.CommitTransactionAsync();

                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.CaptainAvailabilityWasChanged },
                };

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = localizer["appName"],
                    EnglishTitle = localizer["appName"],
                    ArabicMessage = localizer["captainAvailabilityChangeMessageAr"],
                    EnglishMessage = localizer["captainAvailabilityChangeMessageEn"],
                    Data = dataPayload,
                    IsRead = false,
                    Time = DateTime.UtcNow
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

                foreach (AccountNotificationInfo c in captains)
                {
                    if (!c.EnableNotifications || string.IsNullOrWhiteSpace(c.Token))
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
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.CaptainsAvailabilityService, ex,
                    "Error in captains availability service. Failed to update captains");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.CaptainsAvailabilityService, abortException, "Failed to abort transaction");
                }
            }
            finally
            {
                try
                {
                    session?.Dispose();
                }
                catch (Exception disposeException)
                {
                    logger.LogWarning(LoggingEvents.CaptainsAvailabilityService, disposeException, "Failed to dispose transaction session");
                }
            }
        }

        public async Task<DatabaseOperationResult> UpdateAvailability(ObjectId captainId, bool availability)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<Captain> captainFilter = Builders<Captain>.Filter.Eq(c => c.Id, captainId);

                if (!availability)
                {
                    captainFilter &= Builders<Captain>.Filter.Where(c => c.CurrentOrders.Count == 0);
                }

                UpdateDefinition<Captain> captainUpdate = Builders<Captain>.Update
                    .Set(c => c.Availability, availability);

                UpdateResult updateCaptainResult = await repository.Captains.UpdateOneAsync(session, captainFilter, captainUpdate);

                CaptainAttendanceRecord attendanceRecord = new CaptainAttendanceRecord()
                {
                    CaptainId = captainId,
                    AttendanceEvent = availability ? CaptainAttendanceEvent.Presence : CaptainAttendanceEvent.Absence,
                    EventTime = DateTime.UtcNow
                };

                await repository.CaptainsAttendanceRecords.InsertOneAsync(session, attendanceRecord);

                await session.CommitTransactionAsync();

                operationResult.Result = updateCaptainResult.IsAcknowledged;
                operationResult.IsModified = updateCaptainResult.IsModified();
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.CaptainsAvailabilityService, ex,
                    "Error in captains availability service. Failed to update captain availability");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.CaptainsAvailabilityService, abortException, "Failed to abort transaction");
                }
            }
            finally
            {
                try
                {
                    session?.Dispose();
                }
                catch (Exception disposeException)
                {
                    logger.LogWarning(LoggingEvents.CaptainsAvailabilityService, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }
    }
}
