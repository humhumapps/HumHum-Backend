using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Shared;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class NotificationStorageService : INotificationStorageService
    {
        private readonly MongoDatabaseRepository repository;
        private readonly ILogger<NotificationStorageService> logger;

        public NotificationStorageService(IOptions<MongoConnectionSettings> settings, ILogger<NotificationStorageService> logger)
        {
            this.logger = logger;

            repository = new MongoDatabaseRepository(settingsOptions: settings, logger: logger);
        }

        public async Task<DatabaseOperationResult> AddNotificationsToAllUsers(AppNotification appNotification)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                List<ObjectIdViewModel> allCaptainsIds = await repository.Captains
                    .Find(session, Builders<Captain>.Filter.Eq(c => c.EnableNotifications, true))
                    .Project(Builders<Captain>.Projection.As<ObjectIdViewModel>())
                    .ToListAsync();

                List<ObjectIdViewModel> allClientsIds = await repository.Clients
                    .Find(session, Builders<Client>.Filter.Eq(c => c.EnableNotifications, true))
                    .Project(Builders<Client>.Projection.As<ObjectIdViewModel>())
                    .ToListAsync();

                IEnumerable<CaptainNotification> captainsNotifications = allCaptainsIds.Select(captainId => new CaptainNotification()
                {
                    CaptainId = captainId.Id,
                    ArabicTitle = appNotification.ArabicTitle,
                    EnglishTitle = appNotification.EnglishTitle,
                    ArabicMessage = appNotification.ArabicMessage,
                    EnglishMessage = appNotification.EnglishMessage,
                    ArabicHtmlContent = appNotification.ArabicHtmlContent,
                    EnglishHtmlContent = appNotification.EnglishHtmlContent,
                    Link = appNotification.Link,
                    Data = appNotification.Data,
                    ExpirationDate = appNotification.ExpirationDate,
                    IsRead = appNotification.IsRead,
                    Time = appNotification.Time
                });

                IEnumerable<ClientNotification> clientsNotification = allClientsIds.Select(clientId => new ClientNotification()
                {
                    ClientId = clientId.Id,
                    ArabicTitle = appNotification.ArabicTitle,
                    EnglishTitle = appNotification.EnglishTitle,
                    ArabicMessage = appNotification.ArabicMessage,
                    EnglishMessage = appNotification.EnglishMessage,
                    ArabicHtmlContent = appNotification.ArabicHtmlContent,
                    EnglishHtmlContent = appNotification.EnglishHtmlContent,
                    Link = appNotification.Link,
                    Data = appNotification.Data,
                    ExpirationDate = appNotification.ExpirationDate,
                    IsRead = appNotification.IsRead,
                    Time = appNotification.Time
                });

                await repository.CaptainsNotifications.InsertManyAsync(session, captainsNotifications);

                await repository.ClientsNotifications.InsertManyAsync(session, clientsNotification);

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.NotificationStorageService, ex, "Failed to add notification to all users");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.NotificationStorageService, abortException, "Failed to abort transaction session");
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
                    logger.LogWarning(LoggingEvents.NotificationStorageService, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> AddNotificationToAllCaptains(AppNotification appNotification)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                List<ObjectIdViewModel> allCaptainsIds = await repository.Captains
                    .Find(session, Builders<Captain>.Filter.Eq(c => c.EnableNotifications, true))
                    .Project(Builders<Captain>.Projection.As<ObjectIdViewModel>())
                    .ToListAsync();

                IEnumerable<CaptainNotification> captainsNotifications = allCaptainsIds.Select(captainId => new CaptainNotification()
                {
                    CaptainId = captainId.Id,
                    ArabicTitle = appNotification.ArabicTitle,
                    EnglishTitle = appNotification.EnglishTitle,
                    ArabicMessage = appNotification.ArabicMessage,
                    EnglishMessage = appNotification.EnglishMessage,
                    ArabicHtmlContent = appNotification.ArabicHtmlContent,
                    EnglishHtmlContent = appNotification.EnglishHtmlContent,
                    Link = appNotification.Link,
                    Data = appNotification.Data,
                    ExpirationDate = appNotification.ExpirationDate,
                    IsRead = appNotification.IsRead,
                    Time = appNotification.Time
                });

                await repository.CaptainsNotifications.InsertManyAsync(session, captainsNotifications);

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.NotificationStorageService, ex, "Failed to add notification to all captains");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.NotificationStorageService, abortException, "Failed to abort transaction session");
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
                    logger.LogWarning(LoggingEvents.NotificationStorageService, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> AddNotificationToAllClients(AppNotification appNotification)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                List<ObjectIdViewModel> allClientsIds = await repository.Clients
                    .Find(session, Builders<Client>.Filter.Eq(c => c.EnableNotifications, true))
                    .Project(Builders<Client>.Projection.As<ObjectIdViewModel>())
                    .ToListAsync();

                IEnumerable<ClientNotification> clientsNotification = allClientsIds.Select(clientId => new ClientNotification()
                {
                    ClientId = clientId.Id,
                    ArabicTitle = appNotification.ArabicTitle,
                    EnglishTitle = appNotification.EnglishTitle,
                    ArabicMessage = appNotification.ArabicMessage,
                    EnglishMessage = appNotification.EnglishMessage,
                    ArabicHtmlContent = appNotification.ArabicHtmlContent,
                    EnglishHtmlContent = appNotification.EnglishHtmlContent,
                    Link = appNotification.Link,
                    Data = appNotification.Data,
                    ExpirationDate = appNotification.ExpirationDate,
                    IsRead = appNotification.IsRead,
                    Time = appNotification.Time
                });

                await repository.ClientsNotifications.InsertManyAsync(session, clientsNotification);

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.NotificationStorageService, ex, "Failed to add notification to all clients");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.NotificationStorageService, abortException, "Failed to abort transaction session");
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
                    logger.LogWarning(LoggingEvents.NotificationStorageService, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> AddNotificationToCaptains(List<ObjectId> captains, AppNotification appNotification)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            try
            {
                IEnumerable<CaptainNotification> captainsNotifications = captains.Select(captainId => new CaptainNotification()
                {
                    CaptainId = captainId,
                    ArabicTitle = appNotification.ArabicTitle,
                    EnglishTitle = appNotification.EnglishTitle,
                    ArabicMessage = appNotification.ArabicMessage,
                    EnglishMessage = appNotification.EnglishMessage,
                    ArabicHtmlContent = appNotification.ArabicHtmlContent,
                    EnglishHtmlContent = appNotification.EnglishHtmlContent,
                    Link = appNotification.Link,
                    Data = appNotification.Data,
                    ExpirationDate = appNotification.ExpirationDate,
                    IsRead = appNotification.IsRead,
                    Time = appNotification.Time
                });

                await repository.CaptainsNotifications.InsertManyAsync(captainsNotifications);

                operationResult.Result = operationResult.IsModified = true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.NotificationStorageService, ex, "Failed to add notification to all captains");
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> AddNotificationToClients(List<ObjectId> clients, AppNotification appNotification)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            try
            {
                IEnumerable<ClientNotification> clientsNotifications = clients.Select(clientId => new ClientNotification()
                {
                    ClientId = clientId,
                    ArabicTitle = appNotification.ArabicTitle,
                    EnglishTitle = appNotification.EnglishTitle,
                    ArabicMessage = appNotification.ArabicMessage,
                    EnglishMessage = appNotification.EnglishMessage,
                    ArabicHtmlContent = appNotification.ArabicHtmlContent,
                    EnglishHtmlContent = appNotification.EnglishHtmlContent,
                    Link = appNotification.Link,
                    Data = appNotification.Data,
                    ExpirationDate = appNotification.ExpirationDate,
                    IsRead = appNotification.IsRead,
                    Time = appNotification.Time
                });

                await repository.ClientsNotifications.InsertManyAsync(clientsNotifications);

                operationResult.Result = operationResult.IsModified = true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.NotificationStorageService, ex, "Failed to add notification to all captains");
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> AddNotificationToCaptain(ObjectId captainId, AppNotification appNotification)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            try
            {
                CaptainNotification captainNotification = new CaptainNotification()
                {
                    CaptainId = captainId,
                    ArabicTitle = appNotification.ArabicTitle,
                    EnglishTitle = appNotification.EnglishTitle,
                    ArabicMessage = appNotification.ArabicMessage,
                    EnglishMessage = appNotification.EnglishMessage,
                    ArabicHtmlContent = appNotification.ArabicHtmlContent,
                    EnglishHtmlContent = appNotification.EnglishHtmlContent,
                    Link = appNotification.Link,
                    Data = appNotification.Data,
                    ExpirationDate = appNotification.ExpirationDate,
                    IsRead = appNotification.IsRead,
                    Time = appNotification.Time
                };

                await repository.CaptainsNotifications.InsertOneAsync(captainNotification);

                operationResult.Result = operationResult.IsModified = true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.NotificationStorageService, ex, "Failed to add notification to captain");
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> AddNotificationToClient(ObjectId clientId, AppNotification appNotification)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            try
            {
                ClientNotification clientNotification = new ClientNotification()
                {
                    ClientId = clientId,
                    ArabicTitle = appNotification.ArabicTitle,
                    EnglishTitle = appNotification.EnglishTitle,
                    ArabicMessage = appNotification.ArabicMessage,
                    EnglishMessage = appNotification.EnglishMessage,
                    ArabicHtmlContent = appNotification.ArabicHtmlContent,
                    EnglishHtmlContent = appNotification.EnglishHtmlContent,
                    Link = appNotification.Link,
                    Data = appNotification.Data,
                    ExpirationDate = appNotification.ExpirationDate,
                    IsRead = appNotification.IsRead,
                    Time = appNotification.Time
                };

                await repository.ClientsNotifications.InsertOneAsync(clientNotification);

                operationResult.Result = operationResult.IsModified = true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.NotificationStorageService, ex, "Failed to add notification to client");
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> AddAdminNotification(UserInfo adminInfo, NotificationType notificationType, AppNotification notification, List<string> targetedCaptains, List<string> targetedClients)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            try
            {
                AdminNotification adminNotification = new AdminNotification(adminInfo, notificationType, notification, targetedCaptains, targetedClients);

                await repository.AdminsNotifications.InsertOneAsync(adminNotification);

                operationResult.Result = operationResult.IsModified = true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.NotificationStorageService, ex, "Failed to add admin notification");
            }

            return operationResult;
        }
    }
}
