using HumHum.Backend.DataModels;
using HumHum.Backend.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IApiKeysCacheService
    {
        public Task<ApiKey> GetApiKey(string key);

        public Task<List<ApiKey>> GetAllKeys();

        public Task<DatabaseOperationResult> SetApiKey(ApiKey apiKey);

        public Task<DatabaseOperationResult> InvalidateApiKey(string key);
    }
}
