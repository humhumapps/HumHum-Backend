using MongoDB.Driver;

namespace HumHum.Backend.Extensions
{
    public static class DeleteResultExtensions
    {
        public static bool IsModified(this DeleteResult deleteResult)
        {
            return deleteResult.IsAcknowledged && deleteResult.DeletedCount > 0;
        }
    }
}
