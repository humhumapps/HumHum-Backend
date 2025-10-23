using HumHum.Backend.Models;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IDeletionTransactionalRepository
    {
        Task<DatabaseOperationResult> DeleteAsync<TDocument>(FilterDefinition<BsonDocument> filter)
            where TDocument : IDocument;

        Task<DatabaseOperationResult> DeleteThenUpdateAsync<TDocument, TUpdatedDocument>(FilterDefinition<BsonDocument> filter,
            FilterDefinition<TUpdatedDocument> updateFilter, UpdateDefinition<TUpdatedDocument> update, bool getDeletedItemsIds = false)
            where TDocument : IDocument where TUpdatedDocument : IDocument;
    }
}
