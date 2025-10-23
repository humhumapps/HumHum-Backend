using HumHum.Backend.DataModels;
using HumHum.Backend.Models;
using MongoDB.Bson;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface ICaptainsAccountsService
    {
        Task<bool> CheckCaptainsAccountsAsync();

        Task<DatabaseOperationResult> DeleteAccountAsync(Captain captain, DeletionReason deletionReason);

        Task<DatabaseOperationResult> DeleteVehiclesModel(ObjectId vehicleBrandId, ObjectId vehicleModelId);
    }
}
