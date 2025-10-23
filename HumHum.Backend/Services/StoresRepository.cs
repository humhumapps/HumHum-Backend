using HumHum.Backend.ApiModels.Clients;
using HumHum.Backend.ApiModels.Clients.Orders;
using HumHum.Backend.Areas.Admins.Pages.Stores;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins.Employees;
using HumHum.Backend.ViewModels.Admins.Stores;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Shared.Captains;
using HumHum.Backend.ViewModels.Shared.Stores;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class StoresRepository : IStoresRepository
    {
        private readonly ILogger<StoresRepository> logger;
        private readonly MongoDatabaseRepository repository;

        public StoresRepository(IOptions<MongoConnectionSettings> settings, ILogger<StoresRepository> logger)
        {
            this.logger = logger;

            repository = new MongoDatabaseRepository(settingsOptions: settings, logger: logger);
        }

        public async Task<(long count, IReadOnlyList<StoreViewModel> stores)> GetStoresAsync(int page, int pageSize,
                   FilterDefinition<Store> storesFilter, FilterDefinition<StoreViewModel> storesViewModelsFilter,
                   string sort)
        {
            try
            {
                //Stores Categories stage
                var storeStoreCategoryId = new ExpressionFieldDefinition<Store, List<ObjectId>>(s => s.Categories);

                var storeCategoryId = new ExpressionFieldDefinition<StoreCategory, ObjectId>(sc => sc.Id);

                string storeCategoryField = new ExpressionFieldDefinition<StoreViewModel, List<StoreCategory>>(s => s.StoresCategories).RenderField();

                var lookUpStoresCategoriesStage = PipelineStageDefinitionBuilder.Lookup<Store, StoreCategory, StoreViewModel>(repository.Database
                    .GetCollection<StoreCategory>(), storeStoreCategoryId, storeCategoryId, @as: storeCategoryField);

                //Branches Stage
                var storeId = new ExpressionFieldDefinition<StoreViewModel, ObjectId>(s => s.Id);

                var branchStoreId = new ExpressionFieldDefinition<Branch, ObjectId?>(sc => sc.StoreId);

                string branchesField = new ExpressionFieldDefinition<StoreViewModel, List<BranchWithEmployee>>(s => s.Branches).RenderField();

                var lookUpBranchesStage = PipelineStageDefinitionBuilder.Lookup<StoreViewModel, Branch, StoreViewModel>(repository.Database
                    .GetCollection<Branch>(), storeId, branchStoreId, @as: branchesField);

                var storesAggregate = repository.Database
                    .GetCollection<Store>()
                    .Aggregate();

                if (storesFilter != null)
                {
                    storesAggregate = storesAggregate.Match(storesFilter);
                }

                var storesViewModelAggregate = storesAggregate
                    .AppendStage(lookUpStoresCategoriesStage)
                    .AppendStage(lookUpBranchesStage);

                if (storesViewModelsFilter != null)
                {
                    storesViewModelAggregate = storesViewModelAggregate.Match(storesViewModelsFilter);
                }

                PipelineStageDefinition<StoreViewModel, StoreViewModel> sortStage;

                switch (sort)
                {
                    case "oldestToNewest":
                        sortStage = PipelineStageDefinitionBuilder.Sort(Builders<StoreViewModel>.Sort.Ascending(d => d.Id));
                        break;
                    case "withLowestBalance":
                        sortStage = PipelineStageDefinitionBuilder.Sort(Builders<StoreViewModel>.Sort.Ascending(d => d.Wallet));
                        break;
                    default:
                        sortStage = PipelineStageDefinitionBuilder.Sort(Builders<StoreViewModel>.Sort.Descending(d => d.Id));
                        break;
                }

                var countFacet = AggregateFacet.Create("count",
                    PipelineDefinition<StoreViewModel, AggregateCountResult>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Count<StoreViewModel>(),
                    }));

                page = page > 0 ? page : 1;
                pageSize = pageSize > 0 ? pageSize : 20;

                var paginationFacet = AggregateFacet.Create("pagination", PipelineDefinition<StoreViewModel, StoreViewModel>
                    .Create(new List<IPipelineStageDefinition>
                    {
                        sortStage,
                        PipelineStageDefinitionBuilder.Skip<StoreViewModel>((page - 1) * pageSize),
                        PipelineStageDefinitionBuilder.Limit<StoreViewModel>(pageSize)
                    }));

                List<AggregateFacetResults> aggregationResults = await storesViewModelAggregate
                    .Facet(countFacet, paginationFacet)
                    .ToListAsync();

                long count = aggregationResults.First()
                    .Facets.First(x => x.Name == "count")
                    .Output<AggregateCountResult>()
                    ?.FirstOrDefault()
                    ?.Count ?? 0;

                IReadOnlyList<StoreViewModel> documents = aggregationResults.First()
                    .Facets.First(x => x.Name == "pagination")
                    .Output<StoreViewModel>();

                return new(count, documents);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.StoresRepository, ex,
                    "Error in stores repository, couldn't get stores");
            }

            return new(0, Array.Empty<StoreViewModel>());
        }

        public async Task<(long count, IReadOnlyList<BranchModel> branches)> GetBranchesAsync(int page, int pageSize,
            GeoNearOptions options, FilterDefinition<BranchModel> filter, ObjectId? clientId, List<OrderWithOffer> orders)
        {
            try
            {
                var nearStage = PipelineStageDefinitionBuilderUtils.GeoNear<Branch, BranchModel>(options);

                var cityNotNullStage = PipelineStageDefinitionBuilder.Match<BranchModel>(b => b.IsAvailable && b.CityId != null);

                var groupStage = new BsonDocumentPipelineStageDefinition<BranchModel, BsonDocument>(
                    BsonDocument.Parse("{ $group: { _id: \"$StoreId\", first: { $first: \"$$ROOT\" } } }"));

                var replaceRootStage = new BsonDocumentPipelineStageDefinition<BsonDocument, BsonDocument>(
                    BsonDocument.Parse("{ $replaceRoot: { \"newRoot\" : \"$first\" } }")
                    );

                var addFieldsStage = new BsonDocumentPipelineStageDefinition<BsonDocument, BranchModel>(
                    BsonDocument.Parse("{ $addFields: { \"IsSpecialStore\": { \"$cond\": [ { $ne: [ \"$EmployeeId\", null ] }, true, false ] } } }")
                    );

                var branchStoreId = new ExpressionFieldDefinition<BranchModel, ObjectId>(b => b.StoreId);

                var storeId = new ExpressionFieldDefinition<Store, ObjectId>(s => s.Id);

                string storeResultField = new ExpressionFieldDefinition<BranchModel, StoreModel>(b => b.Store).RenderField();

                var lookUpStoresStage = PipelineStageDefinitionBuilder.Lookup<BranchModel, Store, BsonDocument>(repository.Database
                    .GetCollection<Store>(), branchStoreId, storeId, @as: storeResultField);

                var unwindStoresStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, BranchModel>(storeResultField);

                string offersResultField = new ExpressionFieldDefinition<BranchModel, List<OfferSummary>>(b => b.CandidatesOffers).RenderField();

                var let = new BsonDocument(new Dictionary<string, object>
                {
                    { "offerStoreId", "$StoreId" },
                });

                string renderedMatchStage = "{ $match: { $expr: { $and: [ { $eq: [ \"$IsActive\", true ] }, { $or: [ { $eq: [ \"$TargetStores\", null ] }, { $in: [ \"$$offerStoreId\", \"$TargetStores\" ] } ] } ] } } }";

                PipelineDefinition<Offer, OfferSummary> lookupPipeline = PipelineDefinition<Offer, OfferSummary>.Create(
                    new BsonDocument[] {
                        BsonDocument.Parse(renderedMatchStage)
                    }
                );

                var lookUpOffersStage = PipelineStageDefinitionBuilder.Lookup<BranchModel, Offer, OfferSummary, List<OfferSummary>, BranchModel>(repository.Database
                    .GetCollection<Offer>(), let, lookupPipeline, offersResultField);

                var matchStage = filter != null ? PipelineStageDefinitionBuilder.Match(filter) : null;

                var aggregateFluent = repository.Database
                    .GetCollection<Branch>()
                    .Aggregate()
                    .AppendStage(nearStage)
                    .AppendStage(cityNotNullStage)
                    .AppendStage(groupStage)
                    .AppendStage(replaceRootStage)
                    .AppendStage(addFieldsStage)
                    .AppendStage(lookUpStoresStage)
                    .AppendStage(unwindStoresStage);

                if (matchStage != null)
                {
                    aggregateFluent = aggregateFluent.AppendStage(matchStage);
                }

                aggregateFluent = aggregateFluent
                    .AppendStage(lookUpOffersStage);

                var countFacet = AggregateFacet.Create("count",
                    PipelineDefinition<BranchModel, AggregateCountResult>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Count<BranchModel>(),
                    }));

                page = page > 0 ? page : 1;
                pageSize = pageSize > 0 ? pageSize : 20;

                var paginationFacet = AggregateFacet.Create("pagination", PipelineDefinition<BranchModel, BranchModel>
                    .Create(new List<IPipelineStageDefinition>
                    {
                        PipelineStageDefinitionBuilder.Skip<BranchModel>((page - 1) * pageSize),
                        PipelineStageDefinitionBuilder.Limit<BranchModel>(pageSize)
                    }));

                var topListPositionSort = Builders<BranchModel>.Sort.Descending("Store.TopListPosition");

                var storeIsSpecialStoreSort = Builders<BranchModel>.Sort.Descending(b => b.IsSpecialStore);

                var storeDistanceSort = Builders<BranchModel>.Sort.Ascending(b => b.Distance);

                var combinedSort = Builders<BranchModel>.Sort.Combine(topListPositionSort, storeIsSpecialStoreSort, storeDistanceSort);

                List<AggregateFacetResults> aggregationResults = await aggregateFluent
                    .Sort(combinedSort)
                    .Facet(countFacet, paginationFacet)
                    .ToListAsync();

                long count = aggregationResults.First()
                    .Facets.First(x => x.Name == "count")
                    .Output<AggregateCountResult>()
                    ?.FirstOrDefault()
                    ?.Count ?? 0;

                IReadOnlyList<BranchModel> documents = aggregationResults.First()
                    .Facets.First(x => x.Name == "pagination")
                    .Output<BranchModel>();

                DateTime nowLocal = DateTime.UtcNow.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier);
                nowLocal = DateTime.SpecifyKind(nowLocal, DateTimeKind.Utc);

                foreach (BranchModel branch in documents)
                {
                    if (branch.WeekWorkSchedule != null)
                    {
                        DayOfWeek dayOfWeek = DateTime.UtcNow.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier).DayOfWeek;

                        switch (dayOfWeek)
                        {
                            case DayOfWeek.Saturday:
                                branch.WorkSchedule = branch.WeekWorkSchedule.Saturday;
                                break;
                            case DayOfWeek.Sunday:
                                branch.WorkSchedule = branch.WeekWorkSchedule.Sunday;
                                break;
                            case DayOfWeek.Monday:
                                branch.WorkSchedule = branch.WeekWorkSchedule.Monday;
                                break;
                            case DayOfWeek.Tuesday:
                                branch.WorkSchedule = branch.WeekWorkSchedule.Tuesday;
                                break;
                            case DayOfWeek.Wednesday:
                                branch.WorkSchedule = branch.WeekWorkSchedule.Wednesday;
                                break;
                            case DayOfWeek.Thursday:
                                branch.WorkSchedule = branch.WeekWorkSchedule.Thursday;
                                break;
                            case DayOfWeek.Friday:
                                branch.WorkSchedule = branch.WeekWorkSchedule.Friday;
                                break;
                        }
                    }

                    switch (branch.WorkSchedule?.ScheduleType)
                    {
                        case ScheduleType.OneShift:
                            branch.IsBranchOpen = DateTimeUtils
                                .IsInTimeOfDayRange(nowLocal, branch.WorkSchedule.FirstShiftStart.Value, branch.WorkSchedule.FirstShiftEnd.Value);
                            break;
                        case ScheduleType.TwoShifts:
                            branch.IsBranchOpen = DateTimeUtils
                                .IsInTimeOfDayRange(nowLocal, branch.WorkSchedule.FirstShiftStart.Value, branch.WorkSchedule.FirstShiftEnd.Value)
                                || DateTimeUtils
                                .IsInTimeOfDayRange(nowLocal, branch.WorkSchedule.SecondShiftStart.Value, branch.WorkSchedule.SecondShiftEnd.Value);
                            break;
                        default:
                            branch.IsBranchOpen = true;
                            break;
                    }

                    branch.CandidatesOffers.Sort((o1, o2) => o1.Position.CompareTo(o2.Position));

                    OfferSummary selectedOffer = branch.CandidatesOffers?.FirstOrDefault(o =>
                    {
                        if (!o.IsActive)
                        {
                            return false;
                        }

                        if (o.RemainingUsage != null && o.RemainingUsage < 1)
                        {
                            return false;
                        }

                        if (o.TargetClients != null && o.TargetClients.All(c => c != clientId))
                        {
                            return false;
                        }

                        if (o.BeginningDate != null && o.BeginningDate > nowLocal)
                        {
                            return false;
                        }

                        if (o.ExpirationDate != null && o.ExpirationDate < nowLocal)
                        {
                            return false;
                        }

                        if (o.OfferStartTime != null && o.OfferEndTime != null
                            && !DateTimeUtils.IsInTimeOfDayRange(nowLocal, o.OfferStartTime.Value, o.OfferEndTime.Value))
                        {
                            return false;
                        }

                        if (o.ClientDailyLimit == null || orders == null)
                        {
                            return true;
                        }

                        int usageCount = orders.Count(order => order.Offer.OfferId == o.Id);

                        return usageCount < o.ClientDailyLimit.Value;
                    });

                    if (selectedOffer != null)
                    {
                        branch.Offer = selectedOffer;
                    }
                }

                return new(count, documents);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.StoresRepository, ex,
                    "Error in stores repository, couldn't get branches");
            }

            return new(0, Array.Empty<BranchModel>());
        }

        public async Task<BranchModel> GetNearestBranchAsync(ObjectId storeId, GeoNearOptions options)
        {
            try
            {
                var nearStage = PipelineStageDefinitionBuilderUtils.GeoNear<Branch, BranchModel>(options);

                var storeMatchStage = PipelineStageDefinitionBuilder.Match<BranchModel>(b => b.StoreId == storeId);

                var branchStoreId = new ExpressionFieldDefinition<BranchModel, ObjectId>(b => b.StoreId);

                var storeIdFieldDefinition = new ExpressionFieldDefinition<Store, ObjectId>(s => s.Id);

                string resultField = new ExpressionFieldDefinition<BranchModel, StoreModel>(b => b.Store).RenderField();

                var lookUpStage = PipelineStageDefinitionBuilder.Lookup<BranchModel, Store, BsonDocument>(repository.Database
                    .GetCollection<Store>(), branchStoreId, storeIdFieldDefinition, @as: resultField);

                var unwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, BranchModel>(resultField);

                var aggregateFluent = repository.Database
                    .GetCollection<Branch>()
                    .Aggregate()
                    .AppendStage(nearStage)
                    .AppendStage(storeMatchStage)
                    .AppendStage(lookUpStage)
                    .AppendStage(unwindStage);

                return await aggregateFluent.FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.StoresRepository, ex,
                    "Error in stores repository, couldn't get branch");
            }

            return null;
        }

        public async Task<List<BranchViewModel>> GetStoreBranchesAsync(FilterDefinition<Branch> branchesFilter)
        {
            try
            {
                IAggregateFluent<Branch> aggregation = repository.Branches
                    .Aggregate()
                    .Match(branchesFilter)
                    .Sort(Builders<Branch>.Sort.Descending(d => d.Id));

                //City lookup stage
                string branchCityIdField = new ExpressionFieldDefinition<Branch, ObjectId?>(c => c.CityId).RenderField();

                string cityIdField = new ExpressionFieldDefinition<City, ObjectId>(c => c.Id).RenderField();

                string cityResultField = new ExpressionFieldDefinition<BranchViewModel, City>(c => c.City).RenderField();

                var cityLookUpAggregate = aggregation.Lookup<City, BsonDocument>(DatabaseDocumentUtils.GetCollectionName<City>(), branchCityIdField, cityIdField, @as: cityResultField);

                var options = new AggregateUnwindOptions<BsonDocument>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                IAggregateFluent<BsonDocument> unwindCitiesAggregate = cityLookUpAggregate.Unwind(cityResultField, options);

                //Employee lookup stage
                string branchEmployeeIdKey = new ExpressionFieldDefinition<Branch, ObjectId?>(b => b.EmployeeId).RenderField();

                string employeeIdKey = new ExpressionFieldDefinition<Employee, ObjectId>(e => e.Id).RenderField();

                string employeeResultField = new ExpressionFieldDefinition<BranchViewModel, EmployeeViewModel>(b => b.Employee).RenderField();

                var employeeLookUpAggregate = unwindCitiesAggregate.Lookup<Employee, BsonDocument>(DatabaseDocumentUtils.GetCollectionName<Employee>(), branchEmployeeIdKey, employeeIdKey, @as: employeeResultField);

                var unwindEmployeesLookup = employeeLookUpAggregate.Unwind(employeeResultField, options);

                //Orders lookup stage
                string branchIdKey = new ExpressionFieldDefinition<BranchViewModel, ObjectId?>(b => b.Id).RenderField();

                string orderBranchIdKey = new ExpressionFieldDefinition<Order, ObjectId?>(o => o.BranchId).RenderField();

                var ordersResultField = new ExpressionFieldDefinition<BranchViewModel, List<ObjectIdViewModel>>(b => b.Orders);

                IAggregateFluent<BranchViewModel> resultAggregate = unwindEmployeesLookup.Lookup<BsonDocument, BranchViewModel>(DatabaseDocumentUtils.GetCollectionName<Order>(),
                    branchIdKey, orderBranchIdKey, @as: ordersResultField);

                List<BranchViewModel> documents = await resultAggregate.ToListAsync();

                return documents;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in stores repository couldn't get store branches");
            }

            return new List<BranchViewModel>();
        }

        public async Task<List<EmployeeDetailsViewModel>> GetEmployeesWithBranches()
        {
            try
            {
                ProjectionDefinition<Employee, EmployeeDetailsViewModel> employeesProjection = new BsonDocumentProjectionDefinition<Employee, EmployeeDetailsViewModel>(
                        BsonDocument.Parse("{ \"_id\" : 1, \"Username\" : 1, \"Name\" : 1, \"MobileNumber\" : 1, \"Email\" : 1, \"Permissions\" : 1, \"ProfilePhoto\" : 1, \"AccountStatus\" : 1, \"DeviceType\" : 1, \"Uid\" : 1,\"Branches\": { $literal: [] } }")
                    );

                IAggregateFluent<EmployeeDetailsViewModel> aggregation = repository.Employees
                    .Aggregate()
                    .Sort(Builders<Employee>.Sort.Descending(d => d.Id))
                    .Project(employeesProjection);

                //Branches lookup stage
                string employeeIdField = new ExpressionFieldDefinition<EmployeeDetailsViewModel, ObjectId>(e => e.Id).RenderField();

                string branchEmployeeIdField = new ExpressionFieldDefinition<Branch, ObjectId?>(b => b.EmployeeId).RenderField();

                string branchResultField = new ExpressionFieldDefinition<EmployeeDetailsViewModel, List<EmployeeBranch>>(c => c.Branches).RenderField();

                var branchLookUpAggregate = aggregation.Lookup<Branch, BsonDocument>(DatabaseDocumentUtils.GetCollectionName<Branch>(), employeeIdField, branchEmployeeIdField, @as: branchResultField);

                //Store lookup stage
                string branchStoreIdKey = "Branches.StoreId";

                var storeIdKey = new ExpressionFieldDefinition<Store, ObjectId>(s => s.Id);

                var storeResultField = new ExpressionFieldDefinition<EmployeeDetailsViewModel, List<StoreDataViewModel>>(e => e.Stores);

                var storeLookUpAggregate = branchLookUpAggregate.Lookup<Store, EmployeeDetailsViewModel>(DatabaseDocumentUtils.GetCollectionName<Store>(), branchStoreIdKey, storeIdKey, @as: storeResultField);

                List<EmployeeDetailsViewModel> documents = await storeLookUpAggregate.ToListAsync();

                return documents;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DatabaseRepository, ex, "Error in stores repository couldn't get employees with branches");
            }

            return new List<EmployeeDetailsViewModel>();
        }

        public async Task<DatabaseOperationResult> UpdateStoreCategoryAsync(ObjectId categoryId, EditStoreCategoryViewModel model, string imageUrl)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<StoreCategory> storeCategoryFilter = Builders<StoreCategory>.Filter.Eq(sc => sc.Id, categoryId);

                UpdateDefinition<StoreCategory> storeCategoryUpdate = Builders<StoreCategory>.Update
                    .Set(sc => sc.ArabicName, model.ArabicName)
                    .Set(sc => sc.EnglishName, model.EnglishName)
                    .Set(sc => sc.Position, model.Position)
                    .Set(sc => sc.IsActive, model.IsActive)
                    .Set(sc => sc.CITCAuthorityId, model.CITCAuthorityId)
                    .Set(sc => sc.CITCCategoryId, model.CITCCategoryId);

                if (!string.IsNullOrWhiteSpace(imageUrl))
                {
                    storeCategoryUpdate = storeCategoryUpdate.Set(sc => sc.Image, imageUrl);
                }

                UpdateResult updateStoreCategoryResult = await repository.StoresCategories.UpdateOneAsync(session, storeCategoryFilter, storeCategoryUpdate);

                //Update stores which has only one category equal to the specified category isActive state
                FilterDefinition<Store> storesFilter = Builders<Store>.Filter.Where(s => s.Categories.Count == 1)
                    & Builders<Store>.Filter.AnyEq(s => s.Categories, categoryId);

                UpdateDefinition<Store> storesUpdate = Builders<Store>.Update.Set(s => s.IsActive, model.IsActive);

                UpdateResult updateStoresResult = await repository.Stores.UpdateManyAsync(session, storesFilter, storesUpdate);

                await session.CommitTransactionAsync();

                operationResult.Result = updateStoreCategoryResult.IsAcknowledged && updateStoresResult.IsAcknowledged;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.StoresRepository, ex,
                    "Error in stores repository, couldn't update store category");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.StoresRepository, abortException, "Failed to abort transaction session");
                }
            }
            finally
            {
                try
                {
                    session?.Dispose();
                }
                catch (Exception disposeException)
                {
                    logger.LogWarning(LoggingEvents.StoresRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }
    }
}
