using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Services;
using HumHum.Backend.ViewModels.Shared.Stores;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace HumHum.Backend.Misc
{
    public class QueriesTest
    {
        public static string GetStoresWithNoEmployee(MongoDatabaseRepository repository)
        {
            //Stores Categories stage
            var storeStoreCategoryId = new ExpressionFieldDefinition<Store, List<ObjectId>>(s => s.Categories);

            var storeCategoryId = new ExpressionFieldDefinition<StoreCategory, ObjectId>(sc => sc.Id);

            string storeCategoryField = new ExpressionFieldDefinition<StoreViewModel, List<StoreCategory>>(s => s.StoresCategories).RenderField();

            var lookUpStoresCategoriesStage = PipelineStageDefinitionBuilder.Lookup<Store, StoreCategory, StoreViewModel>(repository.Database
                .GetCollection<StoreCategory>(), storeStoreCategoryId, storeCategoryId, @as: storeCategoryField);

            /*                var unwindOptions = new AggregateUnwindOptions<StoreViewModel>()
                            {
                                PreserveNullAndEmptyArrays = true
                            };*/

            //var unwindStoresCategoriesStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, StoreViewModel>(storeCategoryField, unwindOptions);

            //Branches Stage
            var storeId = new ExpressionFieldDefinition<StoreViewModel, ObjectId>(s => s.Id);

            var branchStoreId = new ExpressionFieldDefinition<Branch, ObjectId?>(sc => sc.StoreId);

            string branchesField = new ExpressionFieldDefinition<StoreViewModel, List<BranchWithEmployee>>(s => s.Branches).RenderField();

            var lookUpBranchesStage = PipelineStageDefinitionBuilder.Lookup<StoreViewModel, Branch, StoreViewModel>(repository.Database
                .GetCollection<Branch>(), storeId, branchStoreId, @as: branchesField);

            Expression<Func<StoreViewModel, bool>> storesViewModelFilter = s => s.StoresCategories != null && s.StoresCategories.Count > 0 && s.StoresCategories[0].Id == ObjectId.Empty && s.Branches.Any(b => b.EmployeeId != null);

            var storesViewModelAggregate = repository.Database
                .GetCollection<Store>()
                .Aggregate()
                .AppendStage(lookUpStoresCategoriesStage)
                //.AppendStage(unwindStoresCategoriesStage)
                .AppendStage(lookUpBranchesStage)
                .Match(storesViewModelFilter);

            string aggregateJson = storesViewModelAggregate.ToString();

            return aggregateJson;
        }
    }
}
