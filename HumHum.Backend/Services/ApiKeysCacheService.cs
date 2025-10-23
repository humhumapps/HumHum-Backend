using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Models;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class ApiKeysCacheService : IApiKeysCacheService
    {
        private readonly IDatabaseRepository<ApiKey> repository;

        public ApiKeysCacheService(IDatabaseRepository<ApiKey> repository)
        {
            this.repository = repository;
        }

        public async Task<ApiKey> GetApiKey(string key)
        {
            FilterDefinition<ApiKey> filter = Builders<ApiKey>.Filter.Eq(ak => ak.Key, key);

            return await repository.GetOneAsync(filter);
        }


        public async Task<List<ApiKey>> GetAllKeys()
        {
            return await repository.GetAllAsync();
        }

        public async Task<DatabaseOperationResult> SetApiKey(ApiKey apiKey)
        {
            DatabaseOperationResult operationResult = await repository.InsertOneAsync(apiKey);

            return operationResult;
        }

        public async Task<DatabaseOperationResult> InvalidateApiKey(string key)
        {
            FilterDefinition<ApiKey> filter = Builders<ApiKey>.Filter.Eq(ak => ak.Key, key);

            DatabaseOperationResult operationResult = await repository.DeleteOneAsync(filter);

            return operationResult;
        }
    }
}
