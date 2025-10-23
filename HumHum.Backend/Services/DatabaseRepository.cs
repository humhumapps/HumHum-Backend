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
using MongoDB.Driver.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class DatabaseRepository<TDocument> : IDatabaseRepository<TDocument> where TDocument : IDocument
    {
        private readonly ILogger<DatabaseRepository<TDocument>> logger;
        private readonly MongoDatabaseRepository repository;

        public DatabaseRepository(IOptions<MongoConnectionSettings> settings, ILogger<DatabaseRepository<TDocument>> logger)
        {
            this.logger = logger;

            repository = new MongoDatabaseRepository(settingsOptions: settings, logger: logger);
        }

        public async Task<TDocument> GetOneAsync(FilterDefinition<TDocument> filter,
            ProjectionDefinition<TDocument> projection = null)
        {
            try
            {
                IFindFluent<TDocument, TDocument> find = repository.Database.GetCollection<TDocument>().Find(filter);

                if (projection == null)
                {
                    return await find.FirstOrDefaultAsync();
                }
                else
                {
                    return await find.Project<TDocument>(projection).FirstOrDefaultAsync();
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(eventId: LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return default;
        }

        public async Task<TResult> GetOneAsAsync<TResult>(FilterDefinition<TDocument> filter,
            ProjectionDefinition<TDocument, TResult> projection)
        {
            try
            {
                return await repository.Database.GetCollection<TDocument>()
                    .Find(filter).Project(projection).FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                logger.LogWarning(eventId: LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return default;
        }

        public async Task<List<TDocument>> GetAllAsync(ProjectionDefinition<TDocument> projection = null,
            SortDefinition<TDocument> sort = null)
        {
            return await GetManyAsync(Builders<TDocument>.Filter.Empty, projection, sort);
        }

        public async Task<List<TDocument>> GetManyAsync(FilterDefinition<TDocument> filter,
            ProjectionDefinition<TDocument> projection = null, SortDefinition<TDocument> sort = null,
            int? skip = null, int? limit = null)
        {
            try
            {
                IFindFluent<TDocument, TDocument> find = repository.Database.GetCollection<TDocument>().Find(filter);

                if (projection != null)
                {
                    find = find.Project<TDocument>(projection);
                }

                if (sort != null)
                {
                    find = find.Sort(sort);
                }

                if (skip != null)
                {
                    find = find.Skip(skip);
                }

                if (limit != null)
                {
                    find = find.Limit(limit);
                }

                return await find.ToListAsync();
            }
            catch (Exception ex)
            {
                logger.LogWarning(eventId: LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return new List<TDocument>();
        }

        public async Task<List<TResult>> GetManyAsAsync<TResult>(FilterDefinition<TDocument> filter,
            ProjectionDefinition<TDocument, TResult> projection, SortDefinition<TDocument> sort = null,
            int? skip = null, int? limit = null)
        {
            try
            {
                IFindFluent<TDocument, TResult> find = repository.Database.GetCollection<TDocument>()
                    .Find(filter).Project(projection);

                if (sort != null)
                {
                    find = find.Sort(sort);
                }

                if (skip != null)
                {
                    find = find.Skip(skip);
                }

                if (limit != null)
                {
                    find = find.Limit(limit);
                }

                return await find.ToListAsync();
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return new List<TResult>();
        }

        public async Task<(long count, IReadOnlyList<TResult> documents)> GetManyAsync<TResult>(
            int? page, int? pageSize, FilterDefinition<TDocument> filter,
            ProjectionDefinition<TDocument, TResult> projection,
            SortDefinition<TDocument> sort = null)
        {
            try
            {
                var countFacet = AggregateFacet.Create("count",
                    PipelineDefinition<TDocument, AggregateCountResult>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Count<TDocument>()
                    }));

                List<IPipelineStageDefinition> stages = new List<IPipelineStageDefinition>();

                if (page != null && pageSize != null)
                {
                    page = page > 0 ? page : 1;
                    pageSize = pageSize > 0 ? pageSize : 10;

                    stages.Add(PipelineStageDefinitionBuilder.Skip<TDocument>((page.Value - 1) * pageSize.Value));

                    stages.Add(PipelineStageDefinitionBuilder.Limit<TDocument>(pageSize.Value));
                }

                if (projection != null)
                {
                    stages.Add(PipelineStageDefinitionBuilder.Project(projection));
                }

                var dataFacet = AggregateFacet.Create("data", PipelineDefinition<TDocument, TResult>.Create(stages));

                IAggregateFluent<TDocument> aggregation = repository.Database
                    .GetCollection<TDocument>().Aggregate()
                    .Match(filter);

                List<AggregateFacetResults> aggregationResults = await aggregation
                    .Sort(sort ?? Builders<TDocument>.Sort.Descending(d => d.Id))
                    .Facet(countFacet, dataFacet)
                    .ToListAsync();

                long count = aggregationResults.First()
                    .Facets.First(x => x.Name == "count")
                    .Output<AggregateCountResult>()
                    ?.FirstOrDefault()
                    ?.Count ?? 0;

                IReadOnlyList<TResult> documents = aggregationResults.First()
                    .Facets.First(x => x.Name == "data")
                    .Output<TResult>();

                return (count, documents);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return (0, Array.Empty<TResult>());
        }

        public async Task<DatabaseOperationResult> InsertOneAsync(TDocument document)
        {
            DatabaseOperationResult operation = new DatabaseOperationResult();

            try
            {
                await repository.Database.GetCollection<TDocument>().InsertOneAsync(document);

                operation.Result = document.Id != ObjectId.Empty;
            }
            catch (Exception ex)
            {
                operation.Result = false;
                operation.Error = ex;

                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return operation;
        }

        public async Task<DatabaseOperationResult> UpdateOneAsync(FilterDefinition<TDocument> filter, UpdateDefinition<TDocument> update, UpdateOptions updateOptions = null)
        {
            DatabaseOperationResult operation = new DatabaseOperationResult();

            try
            {
                UpdateResult updateResult = updateOptions == null ?
                    await repository.Database.GetCollection<TDocument>().UpdateOneAsync(filter, update) :
                    await repository.Database.GetCollection<TDocument>().UpdateOneAsync(filter, update, updateOptions);

                operation.Result = updateResult.IsAcknowledged;
                operation.IsModified = updateResult.IsModified();
            }
            catch (Exception ex)
            {
                operation.Result = false;
                operation.Error = ex;

                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return operation;
        }

        public async Task<DatabaseOperationResult> BulkUpdatesAsync(List<UpdateOneModel<TDocument>> writes)
        {
            DatabaseOperationResult operation = new DatabaseOperationResult();

            try
            {
                BulkWriteResult<TDocument> updateResult = await repository.Database.GetCollection<TDocument>().BulkWriteAsync(writes);

                operation.Result = updateResult.IsAcknowledged;
                operation.IsModified = updateResult.IsModifiedCountAvailable && updateResult.ModifiedCount == writes.Count;
            }
            catch (Exception ex)
            {
                operation.Result = false;
                operation.Error = ex;

                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return operation;
        }

        public async Task<DatabaseOperationResult> FindAndUpdateOneAsync(FilterDefinition<TDocument> filter, UpdateDefinition<TDocument> update,
            ProjectionDefinition<TDocument> projection = null, bool isUpsert = false)
        {
            DatabaseOperationResult operation = new DatabaseOperationResult();

            try
            {
                var options = new FindOneAndUpdateOptions<TDocument>() { ReturnDocument = ReturnDocument.After, IsUpsert = isUpsert };

                if (projection != null)
                    options.Projection = projection;

                TDocument document = await repository.Database.GetCollection<TDocument>().FindOneAndUpdateAsync(filter, update, options);

                operation.Result = true;
                operation.IsModified = document != null;
                operation.Data = document;

                return operation;
            }
            catch (Exception ex)
            {
                operation.Result = false;
                operation.Error = ex;

                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return operation;
        }

        public async Task<DatabaseOperationResult> FindAsAndUpdateOneAsync<TResult>(FilterDefinition<TDocument> filter, UpdateDefinition<TDocument> update,
            ProjectionDefinition<TDocument, TResult> projection = null, bool isUpsert = false)
        {
            DatabaseOperationResult operation = new DatabaseOperationResult();

            try
            {
                var options = new FindOneAndUpdateOptions<TDocument, TResult>() { ReturnDocument = ReturnDocument.After, IsUpsert = isUpsert };

                if (projection != null)
                    options.Projection = projection;

                TResult document = await repository.Database.GetCollection<TDocument>().FindOneAndUpdateAsync(filter, update, options);

                operation.Result = true;
                operation.IsModified = document != null;
                operation.Data = document;

                return operation;
            }
            catch (Exception ex)
            {
                operation.Result = false;
                operation.Error = ex;

                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return operation;
        }

        public async Task<DatabaseOperationResult> UpdateManyAsync(FilterDefinition<TDocument> filter, UpdateDefinition<TDocument> update, UpdateOptions updateOptions = null)
        {
            DatabaseOperationResult operation = new DatabaseOperationResult();

            try
            {
                UpdateResult updateResult = updateOptions == null ?
                    await repository.Database.GetCollection<TDocument>().UpdateManyAsync(filter, update) :
                    await repository.Database.GetCollection<TDocument>().UpdateManyAsync(filter, update, updateOptions);

                operation.Result = updateResult.IsAcknowledged;
                operation.IsModified = updateResult.IsModified();
            }
            catch (Exception ex)
            {
                operation.Result = false;
                operation.Error = ex;

                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return operation;
        }

        public async Task<DatabaseOperationResult> DeleteOneAsync(FilterDefinition<TDocument> filter)
        {
            DatabaseOperationResult operation = new DatabaseOperationResult();

            try
            {
                DeleteResult deleteResult = await repository.Database.GetCollection<TDocument>().DeleteOneAsync(filter);

                operation.Result = deleteResult.IsAcknowledged;
                operation.IsModified = deleteResult.IsModified();
            }
            catch (Exception ex)
            {
                operation.Result = false;
                operation.Error = ex;

                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return operation;
        }

        public async Task<DatabaseOperationResult> DeleteManyAsync(FilterDefinition<TDocument> filter)
        {
            DatabaseOperationResult operation = new DatabaseOperationResult();

            try
            {
                DeleteResult deleteResult = await repository.Database.GetCollection<TDocument>().DeleteManyAsync(filter);

                operation.Result = deleteResult.IsAcknowledged;
                operation.IsModified = deleteResult.IsModified();
            }
            catch (Exception ex)
            {
                operation.Result = false;
                operation.Error = ex;

                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return operation;
        }

        public async Task<TResult> GetOneJoinedAsync<TInner, TKey, TResult>(Expression<Func<TDocument, bool>> filter,
            Expression<Func<TDocument, TKey>> outerKeySelector, Expression<Func<TInner, TKey>> innerKeySelector,
            Expression<Func<TDocument, TInner, TResult>> resultSelector) where TInner : IDocument
        {
            try
            {
                return await repository.Database.GetCollection<TDocument>().AsQueryable()
                    .Where(filter)
                    .Join(repository.Database.GetCollection<TInner>(), outerKeySelector, innerKeySelector, resultSelector)
                    .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return default;
        }

        public async Task<TResult> GetOneJoinedAsync<TResult>(LookupStageDefinition<TDocument> lookupStage,
            List<ListMemberLookupStageDefinition<TResult>> listMembersLookupStages,
            FilterDefinition<TDocument> filter, ProjectionDefinition<TDocument> projection, SortDefinition<TDocument> sort = null,
            ProjectionDefinition<TResult> resultProjection = null)
        {
            try
            {
                List<IPipelineStageDefinition> stages = new List<IPipelineStageDefinition>
                {
                    PipelineStageDefinitionBuilder.Limit<TDocument>(1)
                };

                if (lookupStage != null)
                {
                    stages.Add(PipelineStageDefinitionBuilder.Lookup<TDocument, BsonDocument, BsonDocument>(repository.Database
                        .GetCollection<BsonDocument>(lookupStage.InnerCollectionName),
                        lookupStage.OuterKey, lookupStage.InnerKey, @as: lookupStage.ResultField));

                    var options = new AggregateUnwindOptions<TResult>()
                    {
                        PreserveNullAndEmptyArrays = true
                    };

                    stages.Add(PipelineStageDefinitionBuilder.Unwind<BsonDocument, TResult>(lookupStage.ResultField, options));
                }
                else
                {
                    stages.Add(PipelineStageDefinitionBuilder.Project(new ProjectionDefinitionBuilder<TDocument>().As<TResult>()));
                }

                if (listMembersLookupStages != null)
                {
                    foreach (var listMemberLookuStage in listMembersLookupStages)
                    {
                        stages.Add(PipelineStageDefinitionBuilder.Lookup<TResult, BsonDocument, TResult>(repository.Database
                            .GetCollection<BsonDocument>(listMemberLookuStage.InnerCollectionName),
                            listMemberLookuStage.OuterKey, listMemberLookuStage.InnerKey, @as: listMemberLookuStage.ResultField));
                    }
                }

                if (resultProjection != null)
                {
                    stages.Add(PipelineStageDefinitionBuilder.Project<TResult, TResult>(resultProjection));
                }

                var dataFacet = AggregateFacet.Create("data", PipelineDefinition<TDocument, TResult>.Create(stages));

                IAggregateFluent<TDocument> aggregation = repository.Database
                    .GetCollection<TDocument>()
                    .Aggregate()
                    .Match(filter);

                if (projection != null)
                {
                    aggregation = aggregation.Project<TDocument>(projection);
                }

                AggregateFacetResults aggregationResults = await aggregation
                    .Facet(dataFacet)
                    .FirstOrDefaultAsync();

                IReadOnlyList<TResult> documents = aggregationResults
                    .Facets.First(x => x.Name == "data")
                    .Output<TResult>();

                return documents.FirstOrDefault();
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return default;
        }

        public async Task<TResult> GetOneGroupJoinedAsync<TInner, TKey, TResult>(Expression<Func<TDocument, bool>> filter,
            Expression<Func<TDocument, TKey>> outerKeySelector, Expression<Func<TInner, TKey>> innerKeySelector,
            Expression<Func<TDocument, IEnumerable<TInner>, TResult>> resultSelector) where TInner : IDocument
        {
            try
            {
                return await repository.Database.GetCollection<TDocument>().AsQueryable()
                    .Where(filter)
                    .GroupJoin(repository.Database.GetCollection<TInner>(), outerKeySelector, innerKeySelector, resultSelector)
                    .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return default;
        }

        public async Task<List<TResult>> GetAllJoinedAsync<TResult>(LookupStageDefinition<TDocument> lookupStage,
            List<ListMemberLookupStageDefinition<TResult>> listMembersLookupStages,
            FilterDefinition<TDocument> filter, ProjectionDefinition<TDocument> projection, SortDefinition<TDocument> sort = null)
        {
            try
            {
                IAggregateFluent<TDocument> aggregation = repository.Database
                    .GetCollection<TDocument>()
                    .Aggregate()
                    .Match(filter)
                    .Sort(sort ?? Builders<TDocument>.Sort.Descending(d => d.Id));

                IAggregateFluent<TResult> resultAggregate;

                if (lookupStage != null)
                {
                    var lookUpAggregate = aggregation.Lookup<BsonDocument, TResult>(lookupStage.InnerCollectionName,
                        lookupStage.OuterKey, lookupStage.InnerKey, @as: lookupStage.ResultField);

                    var options = new AggregateUnwindOptions<TResult>()
                    {
                        PreserveNullAndEmptyArrays = true
                    };

                    resultAggregate = lookUpAggregate.Unwind(lookupStage.ResultField, options);
                }
                else
                {
                    resultAggregate = aggregation.Project(new ProjectionDefinitionBuilder<TDocument>().As<TResult>());
                }

                if (listMembersLookupStages != null)
                {
                    foreach (var listMemberLookuStage in listMembersLookupStages)
                    {
                        resultAggregate = resultAggregate.Lookup<BsonDocument, TResult>(listMemberLookuStage.InnerCollectionName,
                            listMemberLookuStage.OuterKey, listMemberLookuStage.InnerKey, @as: listMemberLookuStage.ResultField);
                    }
                }

                List<TResult> documents = await resultAggregate.ToListAsync();

                return documents;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return new List<TResult>();
        }

        public async Task<List<TResult>> GetJoinedAsync<TInner, TKey, TResult>(Expression<Func<TDocument, bool>> filter,
            Expression<Func<TDocument, TKey>> outerKeySelector, Expression<Func<TInner, TKey>> innerKeySelector,
            Expression<Func<TDocument, TInner, TResult>> resultSelector) where TInner : IDocument
        {
            try
            {
                return await repository.Database.GetCollection<TDocument>().AsQueryable()
                    .Where(filter)
                    .Join(repository.Database.GetCollection<TInner>(), outerKeySelector, innerKeySelector, resultSelector)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return default;
        }

        public async Task<(long count, IReadOnlyList<TResult> documents)> GetJoinedAsync<TResult>(
            int? page, int? pageSize, LookupStageDefinition<TDocument> lookupStage,
            List<ListMemberLookupStageDefinition<TResult>> listMembersLookupStages,
            FilterDefinition<TDocument> filter, ProjectionDefinition<TDocument> projection, SortDefinition<TDocument> sort = null,
            ProjectionDefinition<TResult> resultProjection = null)
        {
            try
            {
                var countFacet = AggregateFacet.Create("count",
                    PipelineDefinition<TDocument, AggregateCountResult>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Count<TDocument>()
                    }));

                List<IPipelineStageDefinition> stages = new List<IPipelineStageDefinition>();

                if (page != null && pageSize != null)
                {
                    page = page > 0 ? page : 1;
                    pageSize = pageSize > 0 ? pageSize : 10;

                    stages.Add(PipelineStageDefinitionBuilder.Skip<TDocument>((page.Value - 1) * pageSize.Value));

                    stages.Add(PipelineStageDefinitionBuilder.Limit<TDocument>(pageSize.Value));
                }

                if (lookupStage != null)
                {
                    stages.Add(PipelineStageDefinitionBuilder.Lookup<TDocument, BsonDocument, BsonDocument>(repository.Database
                        .GetCollection<BsonDocument>(lookupStage.InnerCollectionName),
                        lookupStage.OuterKey, lookupStage.InnerKey, @as: lookupStage.ResultField));

                    var options = new AggregateUnwindOptions<TResult>()
                    {
                        PreserveNullAndEmptyArrays = true
                    };

                    stages.Add(PipelineStageDefinitionBuilder.Unwind<BsonDocument, TResult>(lookupStage.ResultField, options));
                }
                else
                {
                    stages.Add(PipelineStageDefinitionBuilder.Project(new ProjectionDefinitionBuilder<TDocument>().As<TResult>()));
                }

                if (listMembersLookupStages != null)
                {
                    foreach (var listMemberLookuStage in listMembersLookupStages)
                    {
                        stages.Add(PipelineStageDefinitionBuilder.Lookup<TResult, BsonDocument, TResult>(repository.Database
                            .GetCollection<BsonDocument>(listMemberLookuStage.InnerCollectionName),
                            listMemberLookuStage.OuterKey, listMemberLookuStage.InnerKey, @as: listMemberLookuStage.ResultField));
                    }
                }

                if (resultProjection != null)
                {
                    stages.Add(PipelineStageDefinitionBuilder.Project<TResult, TResult>(resultProjection));
                }

                var dataFacet = AggregateFacet.Create("data", PipelineDefinition<TDocument, TResult>.Create(stages));

                IAggregateFluent<TDocument> aggregation = repository.Database
                    .GetCollection<TDocument>()
                    .Aggregate()
                    .Match(filter);

                if (projection != null)
                {
                    aggregation = aggregation.Project<TDocument>(projection);
                }

                List<AggregateFacetResults> aggregationResults = await aggregation
                    .Sort(sort ?? Builders<TDocument>.Sort.Descending(d => d.Id))
                    .Facet(countFacet, dataFacet)
                    .ToListAsync();

                long count = aggregationResults.First()
                    .Facets.First(x => x.Name == "count")
                    .Output<AggregateCountResult>()
                    ?.FirstOrDefault()
                    ?.Count ?? 0;

                IReadOnlyList<TResult> documents = aggregationResults.First()
                    .Facets.First(x => x.Name == "data")
                    .Output<TResult>();

                return (count, documents);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return (0, Array.Empty<TResult>());
        }

        public async Task<List<TResult>> GetGroupJoinedAsync<TInner, TKey, TResult>(Expression<Func<TDocument, bool>> filter,
            Expression<Func<TDocument, TKey>> outerKeySelector, Expression<Func<TInner, TKey>> innerKeySelector,
            Expression<Func<TDocument, IEnumerable<TInner>, TResult>> resultSelector) where TInner : IDocument
        {
            try
            {
                return await repository.Database.GetCollection<TDocument>().AsQueryable()
                    .Where(filter)
                    .GroupJoin(repository.Database.GetCollection<TInner>(), outerKeySelector, innerKeySelector, resultSelector)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return default;
        }

        public async Task<long> CountAsync(FilterDefinition<TDocument> filter)
        {
            try
            {
                return await repository.Database.GetCollection<TDocument>().Find(filter: filter).CountDocumentsAsync();
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return 0;
        }

        public async Task<long> CountAsync(FilterDefinition<BsonDocument> filter)
        {
            try
            {
                string collectioName = typeof(TDocument).GetCustomAttribute<CollectionAttribute>().Name;

                return await repository.Database.GetCollection<BsonDocument>(collectioName).Find(filter: filter).CountDocumentsAsync();
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in {0}(s) repository", typeof(TDocument).Name);
            }

            return 0;
        }

        public MongoDatabaseRepository GetRepository()
        {
            return repository;
        }
    }
}
