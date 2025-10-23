using HumHum.Backend.Interfaces;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace HumHum.Backend.Misc
{
    public static class ChatHubUtils
    {
        public static async Task<bool> TryNotifyUser<THub, TDocument>(string userId, TDocument message, IServiceProvider serviceProvider,
            ILogger logger, string eventName = "NewMessage") where THub : Hub where TDocument : IDocument
        {
            try
            {
                var supportChatHub = serviceProvider.GetService<IHubContext<THub>>();

                await supportChatHub.Clients.User(userId).SendAsync(eventName, message);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.NotifyUserNewSupportMessage, ex, "Failed to notify user");
            }

            return false;
        }
    }
}
