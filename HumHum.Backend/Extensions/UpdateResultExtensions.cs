using MongoDB.Driver;

namespace HumHum.Backend.Extensions
{
    public static class UpdateResultExtensions
    {
        public static bool IsModified(this UpdateResult updateResult)
        {
            return updateResult.IsAcknowledged && updateResult.IsModifiedCountAvailable && updateResult.ModifiedCount > 0;
        }
    }
}
