using HumHum.Backend.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface INotificationService
    {
        Task<bool> NotifyAllAsync(string topic, NotificationPayload notification, Dictionary<string, string> data, int? timeToLive = null);

        Task<bool> NotifyAllCaptainsAsync(string topic, NotificationPayload notification, Dictionary<string, string> data, int? timeToLive = null);

        Task<bool> NotifyAllClientsAsync(string topic, NotificationPayload notification, Dictionary<string, string> data, int? timeToLive = null);

        Task<bool> NotifyCaptainsAsync(NotificationPayload notification, Dictionary<string, string> data, List<string> tokens, string category = null, int? timeToLive = null);

        Task<bool> NotifyClientsAsync(NotificationPayload notification, Dictionary<string, string> data, List<string> tokens, int? timeToLive = null);

        Task<bool> NotifyAdminsAsync(NotificationPayload notification, Dictionary<string, string> data, List<string> tokens, int? timeToLive = null);

        Task<bool> NotifyCaptainAsync(NotificationPayload notification, Dictionary<string, string> data, string token, string category = null, int? timeToLive = null);

        Task<bool> NotifyClientAsync(NotificationPayload notification, Dictionary<string, string> data, string token, int? timeToLive = null);

        Task<bool> NotifyEmployeeAsync(NotificationPayload notification, Dictionary<string, string> data, string token, int? timeToLive = null);
    }
}
