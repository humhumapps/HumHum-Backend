using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class GrubtechBranchesRepository : IGrubtechBranchesRepository
    {
        private readonly MongoDatabaseRepository repository;
        private readonly ILogger<GrubtechBranchesRepository> logger;

        public GrubtechBranchesRepository(IOptions<MongoConnectionSettings> connectionSettings,
            ILogger<GrubtechBranchesRepository> logger)
        {
            this.repository = new MongoDatabaseRepository(connectionSettings, logger);
            this.logger = logger;
        }

        public async Task<GrubtechBranchProducts> GetBranchProducts(FilterDefinition<GrubtechBranchProducts> branchProductsFilter)
        {
            try
            {
                return await repository.GrubtechBranchesProducts.Find(branchProductsFilter).FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.GrubtechBranchesRepository, ex,
                    "Error in grubtech branches repository, failed to get branch products");
            }

            return null;
        }

        public async Task<DatabaseOperationResult> ClearGrubtechMenu(ObjectId branchId, string grubtechBranchId, string menuId)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<Branch> branchFilter = Builders<Branch>.Filter.Eq(b => b.Id, branchId);

                UpdateDefinition<Branch> branchUpdate = Builders<Branch>.Update.Set(b => b.IsAvailable, false);

                UpdateResult updateBranchResult = await repository.Branches.UpdateOneAsync(session, branchFilter, branchUpdate);

                FilterDefinition<GrubtechBranchProducts> branchProductsFilter = Builders<GrubtechBranchProducts>.Filter.Eq(b => b.GrubtechBranchId, grubtechBranchId);

                UpdateDefinition<GrubtechBranchProducts> branchProductsUpdate = Builders<GrubtechBranchProducts>.Update
                    .Set(b => b.Id, ObjectId.GenerateNewId())
                    .Set(b => b.BranchId, branchId)
                    .Set(b => b.GrubtechBranchId, grubtechBranchId)
                    .Set(b => b.MenuId, menuId)
                    .Set(b => b.ArabicName, null)
                    .Set(b => b.EnglishName, null)
                    .Set(b => b.ArabicDescription, null)
                    .Set(b => b.EnglishDescription, null)
                    .Set(b => b.ImageUrl, null)
                    .Set(b => b.CurrencyCode, null)
                    .Set(b => b.Categories, null)
                    .Set(b => b.Tags, null);

                UpdateOptions updateOptions = new UpdateOptions()
                {
                    IsUpsert = true
                };

                UpdateResult updateBranchProductsResult = await repository.GrubtechBranchesProducts.UpdateOneAsync(session, branchProductsFilter, branchProductsUpdate, updateOptions);

                await session.CommitTransactionAsync();

                operationResult.Result = updateBranchResult.IsAcknowledged && updateBranchProductsResult.IsAcknowledged;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.GrubtechBranchesRepository, ex,
                    "Error in grubtech branches repository, couldn't disable branch and clear menu");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.GrubtechBranchesRepository, abortException, "Failed to abort transaction session");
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
                    logger.LogWarning(LoggingEvents.GrubtechBranchesRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> InsertOrUpdateGrubtechMenu(ObjectId branchId, string grubtechBranchId, GrubtechBranchProducts menu)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<Branch> branchFilter = Builders<Branch>.Filter.Eq(b => b.Id, branchId);

                UpdateDefinition<Branch> branchUpdate = Builders<Branch>.Update.Set(b => b.IsAvailable, true);

                UpdateResult updateBranchResult = await repository.Branches.UpdateOneAsync(session, branchFilter, branchUpdate);

                FilterDefinition<GrubtechBranchProducts> branchProductsFilter = Builders<GrubtechBranchProducts>.Filter.Eq(b => b.GrubtechBranchId, grubtechBranchId);

                UpdateDefinition<GrubtechBranchProducts> branchProductsUpdate = Builders<GrubtechBranchProducts>.Update
                    .Set(b => b.Id, menu.Id)
                    .Set(b => b.BranchId, menu.BranchId)
                    .Set(b => b.GrubtechBranchId, menu.GrubtechBranchId)
                    .Set(b => b.MenuId, menu.MenuId)
                    .Set(b => b.ArabicName, menu.ArabicName)
                    .Set(b => b.EnglishName, menu.EnglishName)
                    .Set(b => b.ArabicDescription, menu.ArabicDescription)
                    .Set(b => b.EnglishDescription, menu.EnglishDescription)
                    .Set(b => b.ImageUrl, menu.ImageUrl)
                    .Set(b => b.CurrencyCode, menu.CurrencyCode)
                    .Set(b => b.Categories, menu.Categories)
                    .Set(b => b.Tags, menu.Tags);

                UpdateOptions updateOptions = new UpdateOptions()
                {
                    IsUpsert = true
                };

                UpdateResult updateBranchProductsResult = await repository.GrubtechBranchesProducts.UpdateOneAsync(session, branchProductsFilter, branchProductsUpdate, updateOptions);

                await session.CommitTransactionAsync();

                operationResult.Result = updateBranchResult.IsAcknowledged && updateBranchProductsResult.IsAcknowledged;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.GrubtechBranchesRepository, ex,
                    "Error in grubtech branches repository, couldn't enable branch and upsert menu");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.GrubtechBranchesRepository, abortException, "Failed to abort transaction session");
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
                    logger.LogWarning(LoggingEvents.GrubtechBranchesRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }
    }
}
