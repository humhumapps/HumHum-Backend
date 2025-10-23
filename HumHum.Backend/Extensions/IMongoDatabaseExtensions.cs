using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using System;
using System.Threading.Tasks;

namespace HumHum.Backend.Extensions
{
    public static class IMongoDatabaseExtensions
    {
        public static async Task CreateCollectionIfNotExistAsync<TDocument>(this IMongoDatabase database,
            ILogger logger, CreateCollectionOptions<TDocument> options = null) where TDocument : IDocument
        {
            try
            {
                string name = DatabaseDocumentUtils.GetCollectionName<TDocument>();

                await database.CreateCollectionAsync(name, options);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.CreateMongoCollection, ex, "Can not create database collection or the collection already exists");
            }
        }

        public static IMongoCollection<TDocument> GetCollection<TDocument>(this IMongoDatabase database) where TDocument : IDocument
        {
            string name = DatabaseDocumentUtils.GetCollectionName<TDocument>();

            return database.GetCollection<TDocument>(name);
        }
    }
}
