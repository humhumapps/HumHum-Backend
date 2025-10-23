using HumHum.Backend.Models;
using MongoDB.Bson;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface ICaptainsAvailabilityService
    {
        Task CheckAvailability();

        Task<DatabaseOperationResult> UpdateAvailability(ObjectId captainId, bool availability);
    }
}
