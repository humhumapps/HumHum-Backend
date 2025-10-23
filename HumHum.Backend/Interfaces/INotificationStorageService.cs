using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Shared;
using MongoDB.Bson;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface INotificationStorageService
    {
        Task<DatabaseOperationResult> AddNotificationsToAllUsers(AppNotification appNotification);

        Task<DatabaseOperationResult> AddNotificationToAllCaptains(AppNotification appNotification);

        Task<DatabaseOperationResult> AddNotificationToAllClients(AppNotification appNotification);

        Task<DatabaseOperationResult> AddNotificationToCaptains(List<ObjectId> captains, AppNotification appNotification);

        Task<DatabaseOperationResult> AddNotificationToClients(List<ObjectId> clients, AppNotification appNotification);

        Task<DatabaseOperationResult> AddNotificationToCaptain(ObjectId captainId, AppNotification appNotification);

        Task<DatabaseOperationResult> AddNotificationToClient(ObjectId clientId, AppNotification appNotification);

        Task<DatabaseOperationResult> AddAdminNotification(UserInfo adminInfo, NotificationType notificationType, AppNotification notification, List<string> targetedCaptains, List<string> targetedClients);
    }
}
