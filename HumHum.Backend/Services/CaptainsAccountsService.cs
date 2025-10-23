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
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class CaptainsAccountsService : ICaptainsAccountsService
    {
        private readonly MongoDatabaseRepository repository;
        private readonly ILogger<CaptainsAccountsService> logger;

        public CaptainsAccountsService(IOptions<MongoConnectionSettings> settings, ILogger<CaptainsAccountsService> logger)
        {
            this.logger = logger;

            repository = new MongoDatabaseRepository(settingsOptions: settings, logger: logger);
        }

        public async Task<bool> CheckCaptainsAccountsAsync()
        {
            try
            {
                FilterDefinition<Captain> filter = Builders<Captain>.Filter.Where(c => !c.HasSalary && c.Wallet < 0M);

                UpdateDefinition<Captain> update = Builders<Captain>.Update.Set(c => c.IsFreezed, true);

                UpdateResult result = await repository.Captains.UpdateManyAsync(filter, update);

                return result.IsAcknowledged;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.CalculateCaptainFees, ex, "Failed to proccess captains accounts");
            }

            return false;
        }

        public async Task<DatabaseOperationResult> DeleteAccountAsync(Captain captain, DeletionReason deletionReason)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                RecycleBin recycleBin = new RecycleBin()
                {
                    DeletedDocumentId = captain.Id,
                    DeletedDocument = captain.ToBsonDocument(),
                    DocumentType = RecycleBin.CaptainType,
                    DeletionReason = deletionReason,
                    DeletionTime = DateTime.UtcNow
                };

                await repository.RecycleBin.InsertOneAsync(session, recycleBin);

                FilterDefinition<Captain> captainFilter = Builders<Captain>.Filter.Eq(c => c.Uid, captain.Uid);

                /*                UpdateDefinition<Captain> captainUpdate = Builders<Captain>.Update
                                    .Set(c => c.Password, null)
                                    .Set(c => c.Name, null)
                                    .Set(c => c.MobileNumber, null)
                                    .Set(c => c.Email, null)
                                    .Set(c => c.Availability, false)
                                    .Set(c => c.ProfilePhoto, null)
                                    .Set(c => c.Location, null)
                                    .Set(c => c.IdNumber, null)
                                    .Set(c => c.VehicleNumber, null)
                                    .Set(c => c.Documents, null)
                                    .Set(c => c.Uid, null)
                                    .Set(c => c.Token, null);*/

                DeleteResult deleteCaptainResult = await repository.Captains.DeleteOneAsync(session, captainFilter);

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = deleteCaptainResult.IsModified();
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.CaptainsAccountsService, ex,
                    "Error in captains accounts service, couldn't delete captain account");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.CaptainsAccountsService, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.CaptainsAccountsService, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> DeleteVehiclesModel(ObjectId vehicleBrandId, ObjectId vehicleModelId)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<VehicleBrand> vehicleBrandFilter = Builders<VehicleBrand>.Filter
                    .Where(vb => vb.Id == vehicleBrandId);

                UpdateDefinition<VehicleBrand> vehicleBrandUpdate = Builders<VehicleBrand>.Update
                    .PullFilter(vb => vb.Models, vm => vm.Id == vehicleModelId);

                UpdateResult updateVehiclesModelResult = await repository.VehiclesBrands.UpdateOneAsync(session, vehicleBrandFilter, vehicleBrandUpdate);

                FilterDefinition<Captain> captainsFilter = Builders<Captain>.Filter
                    .Where(c => c.VehicleBrandData.BrandId == vehicleBrandId && c.VehicleBrandData.ModelId == vehicleModelId);

                UpdateDefinition<Captain> captainsUpdate = Builders<Captain>.Update.Set(c => c.VehicleBrandData, null);

                UpdateResult updateCaptainsResult = await repository.Captains.UpdateManyAsync(session, captainsFilter, captainsUpdate);

                await session.CommitTransactionAsync();

                operationResult.Result = updateVehiclesModelResult.IsAcknowledged && updateCaptainsResult.IsAcknowledged;
                operationResult.IsModified = updateVehiclesModelResult.IsModified();
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.CaptainsAccountsService, ex,
                    "Error in captains accounts service, couldn't delete vehicles model");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.CaptainsAccountsService, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.CaptainsAccountsService, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }
    }
}
