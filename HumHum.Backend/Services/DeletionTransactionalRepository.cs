using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class DeletionTransactionalRepository : IDeletionTransactionalRepository
    {
        private readonly MongoDatabaseRepository repository;
        private readonly ILogger<DeletionTransactionalRepository> logger;
        private IClientSessionHandle session;

        private Dictionary<Type, List<RelatedDocument>> RelatedDocuments = new()
        {
            { typeof(Admin), null },
            { typeof(Advertisement), null },
            { typeof(ApiKey), null },
            { typeof(Branch), null },
            { typeof(Captain), null },
            { typeof(CaptainAccountDeletionReason), null },
            { typeof(CaptainDocumentCategory), null },
            { typeof(CaptainOrderCancellationReason), null },
            { typeof(CaptainSupportTicketCategory), null },
            { typeof(City), null },
            { typeof(Client), null },
            { typeof(ClientAccountDeletionReason), null },
            { typeof(ClientOrderCancellationReason), null },
            { typeof(ClientSupportTicketCategory), null },
            { typeof(Company), null },
            { typeof(Coupon), null },
            { typeof(Employee), Employee.GetRelatedDocuments() },
            { typeof(Offer), null },
            { typeof(Store), null },
            { typeof(StoreCategory), null },
            { typeof(StoreProducts), null },
            { typeof(VehicleBrand), null },
            { typeof(WorkScheduleCategory), null },
        };

        public DeletionTransactionalRepository(IOptions<MongoConnectionSettings> settings,
            ILogger<DeletionTransactionalRepository> logger)
        {
            this.repository = new MongoDatabaseRepository(settings, logger);
            this.logger = logger;
        }

        public async Task<DatabaseOperationResult> DeleteAsync<TDocument>(FilterDefinition<BsonDocument> filter) where TDocument : IDocument
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                var deletionResult = await DeleteRelativeDocuments(typeof(TDocument), filter, false);

                operationResult.Result = deletionResult.result;

                if (operationResult.Result)
                {
                    await session.CommitTransactionAsync();
                }
                else
                {
                    await session.AbortTransactionAsync();
                }
            }
            catch (Exception ex)
            {
                operationResult.Result = false;
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.DeletionTransactionsRepository, ex,
                    "Error in deletion transactional repository, couldn't delete {0}", typeof(TDocument).FullName);

                try
                {
                    await session.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.DeletionTransactionsRepository, abortException, "Failed to abort transaction");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> DeleteThenUpdateAsync<TDocument, TUpdatedDocument>(FilterDefinition<BsonDocument> filter,
            FilterDefinition<TUpdatedDocument> updateFilter, UpdateDefinition<TUpdatedDocument> update, bool getDeletedItemsIds = false)
            where TDocument : IDocument where TUpdatedDocument : IDocument
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                var deleteionResult = await DeleteRelativeDocuments(typeof(TDocument), filter, getDeletedItemsIds);

                operationResult.Result = deleteionResult.result;
                operationResult.Data = deleteionResult.deletedItems;

                if (!operationResult.Result)
                {
                    await session.AbortTransactionAsync();

                    return operationResult;
                }

                UpdateResult updateResult = await repository.Database
                    .GetCollection<TUpdatedDocument>().UpdateManyAsync(session, updateFilter, update);

                operationResult.Result = updateResult.IsAcknowledged;

                if (operationResult.Result)
                {
                    await session.CommitTransactionAsync();
                }
                else
                {
                    await session.AbortTransactionAsync();
                }
            }
            catch (Exception ex)
            {
                operationResult.Result = false;
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.DeletionTransactionsRepository, ex,
                    "Error in deletion transactional repository, couldn't delete {0}", typeof(TDocument).FullName);

                try
                {
                    await session.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.DeletionTransactionsRepository, abortException, "Failed to abort transaction");
                }
            }

            return operationResult;
        }


        private async Task<(bool result, List<ObjectId> deletedItems)> DeleteRelativeDocuments(Type collectionType,
            FilterDefinition<BsonDocument> filter, bool getDeletedItemsIds)
        {
            try
            {
                string collectioName = collectionType.GetCustomAttribute<CollectionAttribute>().Name;

                List<RelatedDocument> relatedDocuments = RelatedDocuments[collectionType];

                List<ObjectId> documents = new List<ObjectId>();

                if (getDeletedItemsIds || relatedDocuments?.Any() == true)
                {
                    ProjectionDefinition<BsonDocument> projection = Builders<BsonDocument>.Projection
                        .Include("_id");

                    documents = (await repository.Database.GetCollection<BsonDocument>(collectioName)
                        .Find(session, filter)
                        .Project(projection).ToListAsync()).Select(document => document["_id"].AsObjectId).ToList();
                }

                if (relatedDocuments?.Any() == true)
                {
                    foreach (RelatedDocument relatedDocument in relatedDocuments)
                    {
                        string relatedCollectionName = relatedDocument.Type.GetCustomAttribute<CollectionAttribute>().Name;

                        FilterDefinition<BsonDocument> relatedDocumentsFilter = Builders<BsonDocument>
                            .Filter
                            .In(relatedDocument.ForeignKey, documents);

                        Type type = relatedDocument.Type;

                        var result = await DeleteRelativeDocuments(type, relatedDocumentsFilter, false);

                        if (!result.result)
                        {
                            return (false, null);
                        }
                    }

                    await repository.Database.GetCollection<BsonDocument>(collectioName).DeleteManyAsync(session, filter);
                }
                else
                {
                    await repository.Database.GetCollection<BsonDocument>(collectioName).DeleteManyAsync(session, filter);
                }

                return (true, documents);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DeletionTransactionsRepository, ex, "Failed to delete {0}", filter.GetType());
            }

            return (false, null);
        }
    }
}
