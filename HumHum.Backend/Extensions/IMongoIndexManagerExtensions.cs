using HumHum.Backend.Misc;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HumHum.Backend.Extensions
{
    public static class IMongoIndexManagerExtensions
    {
        public static async Task CreateIndexIfNotExistsAsync<T>(this IMongoIndexManager<T> mongoIndexManager, CreateIndexModel<T> model, ILogger logger)
        {
            try
            {
                await mongoIndexManager.CreateOneAsync(model);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.CreateMongoIndex, ex, "Can not create index in Mongo database, either database is down or the index already exists");

                /*                if (ex is MongoCommandException && model.Options?.Name != null)
                                {
                                    await mongoIndexManager.DropOneAsync(model.Options.Name);

                                    await CreateIndexIfNotExistsAsync(mongoIndexManager, model, logger);
                                }*/
            }
        }

        public static async Task CreateIndexesIfNotExistAsync<T>(this IMongoIndexManager<T> mongoIndexManager, IEnumerable<CreateIndexModel<T>> models, ILogger logger)
        {
            try
            {
                await mongoIndexManager.CreateManyAsync(models: models);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.CreateMongoIndex, ex, "Can not create indexes in Mongo database, either database is down or on of the indexes already exists");

                /*                if (ex is MongoCommandException)
                                {
                                    IEnumerable<CreateIndexModel<T>> nonNullNameModels = models.Where(model => model.Options?.Name != null);

                                    foreach (var model in nonNullNameModels)
                                    {
                                        await mongoIndexManager.DropOneAsync(model.Options.Name);
                                    }

                                    await CreateIndexesIfNotExistAsync(mongoIndexManager, nonNullNameModels, logger);
                                }*/
            }
        }
    }
}
