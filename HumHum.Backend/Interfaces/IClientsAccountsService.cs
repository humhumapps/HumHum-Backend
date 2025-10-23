using HumHum.Backend.ApiModels.Clients.Orders;
using HumHum.Backend.DataModels;
using HumHum.Backend.Models;
using MongoDB.Bson;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IClientsAccountsService
    {
        Task<ClientWithOrders> GetClientWithTodayOrders(ObjectId uid);

        Task<DatabaseOperationResult> DeleteAccountAsync(Client client, DeletionReason deletionReason);
    }
}
