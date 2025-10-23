using HumHum.Backend.DataModels;
using HumHum.Backend.Models;
using HumHum.Backend.Services;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IDatabaseRepository<TDocument> where TDocument : IDocument
    {
        Task<TDocument> GetOneAsync(FilterDefinition<TDocument> filter,
            ProjectionDefinition<TDocument> projection = null);

        Task<TResult> GetOneAsAsync<TResult>(FilterDefinition<TDocument> filter,
            ProjectionDefinition<TDocument, TResult> projection);

        Task<List<TDocument>> GetAllAsync(ProjectionDefinition<TDocument> projection = null,
            SortDefinition<TDocument> sort = null);

        Task<List<TDocument>> GetManyAsync(FilterDefinition<TDocument> filter,
            ProjectionDefinition<TDocument> projection = null, SortDefinition<TDocument> sort = null,
            int? skip = null, int? limit = null);

        Task<List<TResult>> GetManyAsAsync<TResult>(FilterDefinition<TDocument> filter,
            ProjectionDefinition<TDocument, TResult> projection, SortDefinition<TDocument> sort = null,
            int? skip = null, int? limit = null);

        Task<(long count, IReadOnlyList<TResult> documents)> GetManyAsync<TResult>(
            int? page, int? pageSize, FilterDefinition<TDocument> filter, ProjectionDefinition<TDocument, TResult> projection,
            SortDefinition<TDocument> sort = null);

        Task<DatabaseOperationResult> InsertOneAsync(TDocument document);

        Task<DatabaseOperationResult> UpdateOneAsync(FilterDefinition<TDocument> filter, UpdateDefinition<TDocument> update, UpdateOptions updateOptions = null);

        Task<DatabaseOperationResult> BulkUpdatesAsync(List<UpdateOneModel<TDocument>> writes);

        Task<DatabaseOperationResult> FindAndUpdateOneAsync(FilterDefinition<TDocument> filter, UpdateDefinition<TDocument> update,
            ProjectionDefinition<TDocument> projection = null, bool isUpsert = false);

        Task<DatabaseOperationResult> FindAsAndUpdateOneAsync<TResult>(FilterDefinition<TDocument> filter, UpdateDefinition<TDocument> update,
            ProjectionDefinition<TDocument, TResult> projection, bool isUpsert = false);

        Task<DatabaseOperationResult> UpdateManyAsync(FilterDefinition<TDocument> filter, UpdateDefinition<TDocument> update, UpdateOptions updateOptions = null);

        Task<DatabaseOperationResult> DeleteOneAsync(FilterDefinition<TDocument> filter);

        Task<DatabaseOperationResult> DeleteManyAsync(FilterDefinition<TDocument> filter);

        Task<TResult> GetOneJoinedAsync<TInner, TKey, TResult>(Expression<Func<TDocument, bool>> filter,
            Expression<Func<TDocument, TKey>> outerKeySelector, Expression<Func<TInner, TKey>> innerKeySelector,
            Expression<Func<TDocument, TInner, TResult>> resultSelector) where TInner : IDocument;

        Task<TResult> GetOneJoinedAsync<TResult>(LookupStageDefinition<TDocument> lookupStage,
            List<ListMemberLookupStageDefinition<TResult>> listMembersLookupStages,
            FilterDefinition<TDocument> filter, ProjectionDefinition<TDocument> projection, SortDefinition<TDocument> sort = null,
            ProjectionDefinition<TResult> resultProjection = null);

        Task<TResult> GetOneGroupJoinedAsync<TInner, TKey, TResult>(Expression<Func<TDocument, bool>> filter,
                    Expression<Func<TDocument, TKey>> outerKeySelector, Expression<Func<TInner, TKey>> innerKeySelector,
                    Expression<Func<TDocument, IEnumerable<TInner>, TResult>> resultSelector) where TInner : IDocument;

        Task<List<TResult>> GetAllJoinedAsync<TResult>(LookupStageDefinition<TDocument> lookupStage,
            List<ListMemberLookupStageDefinition<TResult>> listMembersLookupStages,
            FilterDefinition<TDocument> filter, ProjectionDefinition<TDocument> projection, SortDefinition<TDocument> sort = null);

        Task<List<TResult>> GetJoinedAsync<TInner, TKey, TResult>(Expression<Func<TDocument, bool>> filter,
            Expression<Func<TDocument, TKey>> outerKeySelector, Expression<Func<TInner, TKey>> innerKeySelector,
            Expression<Func<TDocument, TInner, TResult>> resultSelector) where TInner : IDocument;

        Task<(long count, IReadOnlyList<TResult> documents)> GetJoinedAsync<TResult>(
            int? page, int? pageSize, LookupStageDefinition<TDocument> lookupStage,
            List<ListMemberLookupStageDefinition<TResult>> listMembersLookupStages,
            FilterDefinition<TDocument> filter, ProjectionDefinition<TDocument> projection, SortDefinition<TDocument> sort = null,
            ProjectionDefinition<TResult> resultProjection = null);

        Task<List<TResult>> GetGroupJoinedAsync<TInner, TKey, TResult>(Expression<Func<TDocument, bool>> filter,
            Expression<Func<TDocument, TKey>> outerKeySelector, Expression<Func<TInner, TKey>> innerKeySelector,
            Expression<Func<TDocument, IEnumerable<TInner>, TResult>> resultSelector) where TInner : IDocument;

        Task<long> CountAsync(FilterDefinition<TDocument> filter);

        Task<long> CountAsync(FilterDefinition<BsonDocument> filter);

        MongoDatabaseRepository GetRepository();
    }
}
