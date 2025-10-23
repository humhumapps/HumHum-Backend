using HumHum.Backend.ViewModels.Admins.TechnicalSupport;
using HumHum.Backend.ViewModels.Shared.TechnicalSupport;
using MongoDB.Bson;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface ISupportChatsRepository
    {
        Task<TechnicalSupportStatisticsViewModel> GetTechnicalSupportStatistics(bool getClientsUnrepliedCount, bool getCaptainsUnrepliedCount, bool getEmployeesUnrepliedCount);

        Task<SupportChatViewModel> GetCaptainSupportChat(ObjectId supportTicketId);

        Task<SupportChatViewModel> GetClientSupportChat(ObjectId supportTicketId);

        Task<SupportChatViewModel> GetEmployeeSupportChat(ObjectId employeeId);

        Task<(long count, IReadOnlyList<SupportChatViewModel> supportChat)> GetCaptainsSupportTickets(int page, int pageSize,
            string ticketsStatus, string search, string captainId);

        Task<(long count, IReadOnlyList<SupportChatViewModel> supportChat)> GetClientsSupportTickets(int page, int pageSize,
             string ticketsStatus, string search, string clientId);

        Task<(long count, IReadOnlyList<SupportChatViewModel> supportChat)> GetEmployeesChats(int page, int pageSize,
             string search);
    }
}
