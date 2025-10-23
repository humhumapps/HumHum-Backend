using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins.Orders;
using HumHum.Backend.ViewModels.Admins.Stores;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Shared.Orders;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class OrdersRatingsRepository : IOrdersRatingsRepository
    {
        private readonly ILogger<OrdersRatingsRepository> logger;
        private readonly MongoDatabaseRepository repository;

        public OrdersRatingsRepository(IOptions<MongoConnectionSettings> settings,
            ILogger<OrdersRatingsRepository> logger)
        {
            this.logger = logger;

            repository = new MongoDatabaseRepository(settingsOptions: settings, logger: logger);
        }


        public async Task<(long count, IReadOnlyList<OrderRatingViewModel> orders)> GetCaptainsRatings(int page, int pageSize, string search, string captainId)
        {
            try
            {
                var aggregateFluent = repository.Database
                    .GetCollection<CaptainRating>()
                    .Aggregate();

                if (!string.IsNullOrWhiteSpace(captainId))
                {
                    ObjectId captainObjectId = new ObjectId(captainId);

                    Expression<Func<CaptainRating, bool>> captainFilter = cr => cr.CaptainId == captainObjectId;

                    aggregateFluent = aggregateFluent.Match(captainFilter);
                }

                string clientsCollectionName = DatabaseDocumentUtils.GetCollectionName<Client>();

                var orderClientId = new ExpressionFieldDefinition<CaptainRating, ObjectId>(c => c.ClientId);

                var clientId = new ExpressionFieldDefinition<Client, ObjectId>(c => c.Id);

                string clientField = new ExpressionFieldDefinition<OrderRatingViewModel, UserInfo>(o => o.Client).RenderField();

                var clientLookUpStage = PipelineStageDefinitionBuilder.Lookup<CaptainRating, BsonDocument, BsonDocument>(
                    repository.Database.GetCollection<BsonDocument>(clientsCollectionName), orderClientId.RenderField(),
                    clientId.RenderField(), @as: clientField);

                IAggregateFluent<BsonDocument> clientsLookUpAggregate = aggregateFluent.AppendStage(clientLookUpStage);

                var unwindOptions = new AggregateUnwindOptions<OrderRatingViewModel>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderRatingViewModel>(clientField, unwindOptions);

                IAggregateFluent<OrderRatingViewModel> unwindAggregate = clientsLookUpAggregate.AppendStage(unwindStage);

                string captainsCollectionName = DatabaseDocumentUtils.GetCollectionName<Captain>();

                var orderCaptainId = new ExpressionFieldDefinition<OrderRatingViewModel, ObjectId>(c => c.CaptainId);

                var captainIdField = new ExpressionFieldDefinition<Captain, ObjectId>(c => c.Id);

                string captainField = new ExpressionFieldDefinition<OrderRatingViewModel, UserInfo>(o => o.Captain).RenderField();

                var captainLookUpStage = PipelineStageDefinitionBuilder.Lookup<OrderRatingViewModel, BsonDocument, BsonDocument>(
                    repository.Database.GetCollection<BsonDocument>(captainsCollectionName), orderCaptainId.RenderField(),
                    captainIdField.RenderField(), @as: captainField);

                var captainsLookupAggregate = unwindAggregate.AppendStage(captainLookUpStage);

                unwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderRatingViewModel>(captainField, unwindOptions);

                unwindAggregate = captainsLookupAggregate.AppendStage(unwindStage);

                if (!string.IsNullOrWhiteSpace(search))
                {
                    Expression<Func<OrderRatingViewModel, bool>> filter = o => o.Client.Name.Contains(search) || o.Client.MobileNumber.Contains(search)
                       || o.Captain.Name.Contains(search) || o.Captain.MobileNumber.Contains(search);

                    unwindAggregate = unwindAggregate.AppendStage(PipelineStageDefinitionBuilder.Match(filter));
                }

                var countFacet = AggregateFacet.Create("count",
                    PipelineDefinition<OrderRatingViewModel, AggregateCountResult>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Count<OrderRatingViewModel>()
                    }));

                page = page > 0 ? page : 1;
                pageSize = pageSize > 0 ? pageSize : 10;

                var paginationFacet = AggregateFacet.Create("pagination", PipelineDefinition<OrderRatingViewModel, OrderRatingViewModel>
                    .Create(new List<IPipelineStageDefinition>
                    {
                        PipelineStageDefinitionBuilder.Skip<OrderRatingViewModel>((page - 1) * pageSize),
                        PipelineStageDefinitionBuilder.Limit<OrderRatingViewModel>(pageSize)
                    }));

                List<AggregateFacetResults> aggregationResults = await unwindAggregate
                    .Sort(Builders<OrderRatingViewModel>.Sort.Descending(d => d.Id))
                    .Facet(countFacet, paginationFacet)
                    .ToListAsync();

                long count = aggregationResults.First()
                    .Facets.First(x => x.Name == "count")
                    .Output<AggregateCountResult>()
                    ?.FirstOrDefault()
                    ?.Count ?? 0;

                IReadOnlyList<OrderRatingViewModel> documents = aggregationResults.First()
                    .Facets.First(x => x.Name == "pagination")
                    .Output<OrderRatingViewModel>();

                return new(count, documents);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.OrdersRatingsRepository, ex,
                    "Error in orders ratings repository, couldn't get captains ratings");
            }

            return new(0, Array.Empty<OrderRatingViewModel>());
        }

        public async Task<(long count, IReadOnlyList<OrderRatingViewModel> orders)> GetClientsRatings(int page, int pageSize, string search, string clientId)
        {
            try
            {
                var aggregateFluent = repository.Database
                    .GetCollection<ClientRating>()
                    .Aggregate();

                if (!string.IsNullOrWhiteSpace(clientId))
                {
                    ObjectId clientObjectId = new ObjectId(clientId);

                    Expression<Func<ClientRating, bool>> clientFilter = cr => cr.ClientId == clientObjectId;

                    aggregateFluent = aggregateFluent.Match(clientFilter);
                }

                string clientsCollectionName = DatabaseDocumentUtils.GetCollectionName<Client>();

                var orderClientId = new ExpressionFieldDefinition<ClientRating, ObjectId>(c => c.ClientId);

                var clientIdField = new ExpressionFieldDefinition<Client, ObjectId>(c => c.Id);

                string clientField = new ExpressionFieldDefinition<OrderRatingViewModel, UserInfo>(o => o.Client).RenderField();

                var clientLookUpStage = PipelineStageDefinitionBuilder.Lookup<ClientRating, BsonDocument, BsonDocument>(
                    repository.Database.GetCollection<BsonDocument>(clientsCollectionName), orderClientId.RenderField(),
                    clientIdField.RenderField(), @as: clientField);

                IAggregateFluent<BsonDocument> lookUpAggregate = aggregateFluent.AppendStage(clientLookUpStage);

                var unwindOptions = new AggregateUnwindOptions<OrderRatingViewModel>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderRatingViewModel>(clientField, unwindOptions);

                IAggregateFluent<OrderRatingViewModel> unwindAggregate = lookUpAggregate.AppendStage(unwindStage);

                string captainsCollectionName = DatabaseDocumentUtils.GetCollectionName<Captain>();

                var orderCaptainId = new ExpressionFieldDefinition<OrderRatingViewModel, ObjectId>(c => c.CaptainId);

                var captainId = new ExpressionFieldDefinition<Captain, ObjectId>(c => c.Id);

                string captainField = new ExpressionFieldDefinition<OrderRatingViewModel, UserInfo>(o => o.Captain).RenderField();

                var captainLookUpStage = PipelineStageDefinitionBuilder.Lookup<OrderRatingViewModel, BsonDocument, BsonDocument>(
                    repository.Database.GetCollection<BsonDocument>(captainsCollectionName), orderCaptainId.RenderField(),
                    captainId.RenderField(), @as: captainField);

                var captainsLookUpAggregate = unwindAggregate.AppendStage(captainLookUpStage);

                unwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderRatingViewModel>(captainField, unwindOptions);

                unwindAggregate = captainsLookUpAggregate.AppendStage(unwindStage);

                if (!string.IsNullOrWhiteSpace(search))
                {
                    Expression<Func<OrderRatingViewModel, bool>> filter = o => o.Client.Name.Contains(search) || o.Client.MobileNumber.Contains(search)
                       || o.Captain.Name.Contains(search) || o.Captain.MobileNumber.Contains(search);

                    unwindAggregate = unwindAggregate.AppendStage(PipelineStageDefinitionBuilder.Match(filter));
                }

                var countFacet = AggregateFacet.Create("count",
                    PipelineDefinition<OrderRatingViewModel, AggregateCountResult>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Count<OrderRatingViewModel>()
                    }));

                page = page > 0 ? page : 1;
                pageSize = pageSize > 0 ? pageSize : 10;

                var paginationFacet = AggregateFacet.Create("pagination", PipelineDefinition<OrderRatingViewModel, OrderRatingViewModel>
                    .Create(new List<IPipelineStageDefinition>
                    {
                        PipelineStageDefinitionBuilder.Skip<OrderRatingViewModel>((page - 1) * pageSize),
                        PipelineStageDefinitionBuilder.Limit<OrderRatingViewModel>(pageSize)
                    }));

                List<AggregateFacetResults> aggregationResults = await unwindAggregate
                    .Sort(Builders<OrderRatingViewModel>.Sort.Descending(d => d.Id))
                    .Facet(countFacet, paginationFacet)
                    .ToListAsync();

                long count = aggregationResults.First()
                    .Facets.First(x => x.Name == "count")
                    .Output<AggregateCountResult>()
                    ?.FirstOrDefault()
                    ?.Count ?? 0;

                IReadOnlyList<OrderRatingViewModel> documents = aggregationResults.First()
                    .Facets.First(x => x.Name == "pagination")
                    .Output<OrderRatingViewModel>();

                return new(count, documents);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.OrdersRatingsRepository, ex,
                    "Error in orders ratings repository, couldn't get clients ratings");
            }

            return new(0, Array.Empty<OrderRatingViewModel>());
        }

        public async Task<(long count, IReadOnlyList<StoreOrderRatingViewModel> orders)> GetStoresRatings(int page, int pageSize, string search, string storeId)
        {
            try
            {
                var aggregateFluent = repository.Database
                .GetCollection<StoreRating>()
                .Aggregate();

                if (!string.IsNullOrWhiteSpace(storeId))
                {
                    ObjectId storeObjectId = new ObjectId(storeId);

                    Expression<Func<StoreRating, bool>> storeRating = sr => sr.StoreId == storeObjectId;

                    aggregateFluent = aggregateFluent.Match(storeRating);
                }

                string storesCollectionName = DatabaseDocumentUtils.GetCollectionName<Store>();

                var orderStoreId = new ExpressionFieldDefinition<StoreRating, ObjectId>(sr => sr.StoreId);

                var storeIdField = new ExpressionFieldDefinition<Store, ObjectId>(s => s.Id);

                string storeField = new ExpressionFieldDefinition<StoreOrderRatingViewModel, StoreDataViewModel>(so => so.Store).RenderField();

                var storeLookUpStage = PipelineStageDefinitionBuilder.Lookup<StoreRating, BsonDocument, BsonDocument>(
                    repository.Database.GetCollection<BsonDocument>(storesCollectionName), orderStoreId.RenderField(),
                    storeIdField.RenderField(), @as: storeField);

                IAggregateFluent<BsonDocument> lookUpAggregate = aggregateFluent.AppendStage(storeLookUpStage);

                var unwindOptions = new AggregateUnwindOptions<StoreOrderRatingViewModel>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, StoreOrderRatingViewModel>(storeField, unwindOptions);

                IAggregateFluent<StoreOrderRatingViewModel> unwindAggregate = lookUpAggregate.AppendStage(unwindStage);

                string clientsCollectionName = DatabaseDocumentUtils.GetCollectionName<Client>();

                var orderClientId = new ExpressionFieldDefinition<StoreOrderRatingViewModel, ObjectId>(c => c.ClientId);

                var clientId = new ExpressionFieldDefinition<Client, ObjectId>(c => c.Id);

                string clientField = new ExpressionFieldDefinition<StoreOrderRatingViewModel, UserInfo>(o => o.Client).RenderField();

                var clientLookUpStage = PipelineStageDefinitionBuilder.Lookup<StoreOrderRatingViewModel, BsonDocument, BsonDocument>(
                    repository.Database.GetCollection<BsonDocument>(clientsCollectionName), orderClientId.RenderField(),
                    clientId.RenderField(), @as: clientField);

                var clientsLookUpAggregate = unwindAggregate.AppendStage(clientLookUpStage);

                unwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, StoreOrderRatingViewModel>(clientField, unwindOptions);

                unwindAggregate = clientsLookUpAggregate.AppendStage(unwindStage);

                if (!string.IsNullOrWhiteSpace(search))
                {
                    Expression<Func<StoreOrderRatingViewModel, bool>> filter = o => o.Store.ArabicName.Contains(search) || o.Store.EnglishName.Contains(search)
                       || o.Client.Name.Contains(search) || o.Client.MobileNumber.Contains(search);

                    unwindAggregate = unwindAggregate.AppendStage(PipelineStageDefinitionBuilder.Match(filter));
                }

                var countFacet = AggregateFacet.Create("count",
                    PipelineDefinition<StoreOrderRatingViewModel, AggregateCountResult>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Count<StoreOrderRatingViewModel>()
                    }));

                page = page > 0 ? page : 1;
                pageSize = pageSize > 0 ? pageSize : 10;

                var paginationFacet = AggregateFacet.Create("pagination", PipelineDefinition<StoreOrderRatingViewModel, StoreOrderRatingViewModel>
                    .Create(new List<IPipelineStageDefinition>
                    {
                        PipelineStageDefinitionBuilder.Skip<StoreOrderRatingViewModel>((page - 1) * pageSize),
                        PipelineStageDefinitionBuilder.Limit<StoreOrderRatingViewModel>(pageSize)
                    }));

                List<AggregateFacetResults> aggregationResults = await unwindAggregate
                    .Sort(Builders<StoreOrderRatingViewModel>.Sort.Descending(d => d.Id))
                    .Facet(countFacet, paginationFacet)
                    .ToListAsync();

                long count = aggregationResults.First()
                    .Facets.First(x => x.Name == "count")
                    .Output<AggregateCountResult>()
                    ?.FirstOrDefault()
                    ?.Count ?? 0;

                IReadOnlyList<StoreOrderRatingViewModel> documents = aggregationResults.First()
                    .Facets.First(x => x.Name == "pagination")
                    .Output<StoreOrderRatingViewModel>();

                return new(count, documents);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.OrdersRatingsRepository, ex,
                    "Error in orders ratings repository, couldn't get stores ratings");
            }

            return new(0, Array.Empty<StoreOrderRatingViewModel>());
        }
    }
}
