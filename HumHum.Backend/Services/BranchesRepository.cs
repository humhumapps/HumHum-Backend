using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins.Stores;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.GeoJsonObjectModel;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class BranchesRepository : IBranchesRepository
    {
        private readonly ILogger<BranchesRepository> logger;
        private readonly MongoDatabaseRepository repository;

        public BranchesRepository(IOptions<MongoConnectionSettings> settings, ILogger<BranchesRepository> logger)
        {
            this.logger = logger;

            repository = new MongoDatabaseRepository(settingsOptions: settings, logger: logger);
        }

        public async Task<DatabaseOperationResult> AddBranchAsync(AddBranchViewModel model)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                ObjectId storeId = new ObjectId(model.StoreId);

                ObjectId? employeeId = string.IsNullOrWhiteSpace(model.EmployeeId) ? null :
                    new ObjectId(model.EmployeeId);

                GeoJsonPoint<GeoJson2DGeographicCoordinates> branchLocation = new(new(longitude: double.Parse(model.Longitude, CultureInfo.InvariantCulture),
                latitude: double.Parse(model.Latitude, CultureInfo.InvariantCulture)));

                WorkSchedule workSchedule = new WorkSchedule()
                {
                    Saturday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(model.Saturday),
                    Sunday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(model.Sunday),
                    Monday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(model.Monday),
                    Tuesday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(model.Tuesday),
                    Wednesday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(model.Wednesday),
                    Thursday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(model.Thursday),
                    Friday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(model.Friday)
                };

                Branch branch = new Branch()
                {
                    StoreId = storeId,
                    EmployeeId = employeeId,
                    EssalyVendor = new EssalyVendor()
                    {
                        Id = model.EssalyVendorId,
                        Name = model.EssalyVendorName,
                        NameAr = model.EssalyVendorNameAr
                    },
                    Address = model.Address,
                    Location = branchLocation,
                    IsAvailable = model.IsAvailable,
                    BranchProducts = new List<BranchProducts>(),
                    WorkSchedule = workSchedule,
                    OrdersReceivingPlatform = model.OrdersReceivingPlatform.Value,
                    ExternalBranchId = model.ExternalBranchId
                };

                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<City> cityFilter = Builders<City>.Filter.GeoIntersects(c => c.ServiceZone, branchLocation);

                City city = await repository.Cities.Find(session, cityFilter).FirstOrDefaultAsync();

                if (city == null || city.ServiceStatus == ServiceStatus.NotAvailable || (city.ServiceStatus == ServiceStatus.Partial && city.TargetStores?.Any(s => s == storeId) != true))
                {
                    branch.CityId = null;
                }
                else
                {
                    branch.CityId = city.Id;
                }

                await repository.Branches.InsertOneAsync(session, branch);

                await session.CommitTransactionAsync();

                operationResult.Result = branch.Id != ObjectId.Empty;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.BranchesRepository, ex,
                    "Error in branches repository, couldn't add new branch");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.BranchesRepository, abortException, "Failed to abort transaction session");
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
                    logger.LogWarning(LoggingEvents.BranchesRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> UpdateBranchAsync(EditBranchViewModel model)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                ObjectId storeId = new ObjectId(model.StoreId);

                ObjectId? employeeId = string.IsNullOrWhiteSpace(model.EmployeeId) ? null :
                    new ObjectId(model.EmployeeId);

                GeoJsonPoint<GeoJson2DGeographicCoordinates> branchLocation = new(new(longitude: double.Parse(model.Longitude, CultureInfo.InvariantCulture),
                latitude: double.Parse(model.Latitude, CultureInfo.InvariantCulture)));

                var update = Builders<Branch>.Update
                    .Set(b => b.StoreId, storeId)
                    .Set(b => b.EmployeeId, employeeId)
                    .Set(b => b.EssalyVendor, new EssalyVendor()
                    {
                        Id = model.EssalyVendorId,
                        Name = model.EssalyVendorName,
                        NameAr = model.EssalyVendorNameAr
                    })
                    .Set(b => b.Address, model.Address)
                    .Set(b => b.Location, branchLocation)
                    .Set(b => b.IsAvailable, model.IsAvailable)
                    .Set(b => b.OrdersReceivingPlatform, model.OrdersReceivingPlatform.Value)
                    .Set(b => b.ExternalBranchId, model.ExternalBranchId);

                WorkSchedule workSchedule = new WorkSchedule()
                {
                    Saturday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(model.Saturday),
                    Sunday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(model.Sunday),
                    Monday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(model.Monday),
                    Tuesday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(model.Tuesday),
                    Wednesday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(model.Wednesday),
                    Thursday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(model.Thursday),
                    Friday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(model.Friday)
                };

                update = update.Set(b => b.WorkSchedule, workSchedule);

                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<City> cityFilter = Builders<City>.Filter.GeoIntersects(c => c.ServiceZone, branchLocation);

                City city = await repository.Cities.Find(session, cityFilter).FirstOrDefaultAsync();

                FilterDefinition<Branch> filter = Builders<Branch>.Filter.Eq(b => b.Id, new ObjectId(model.Id));

                if (city == null || city.ServiceStatus == ServiceStatus.NotAvailable || (city.ServiceStatus == ServiceStatus.Partial && city.TargetStores?.Any(s => s == storeId) != true))
                {
                    update = update.Set(b => b.CityId, null);
                }
                else
                {
                    update = update.Set(b => b.CityId, city.Id);
                }

                UpdateResult updateResult = await repository.Branches.UpdateOneAsync(session, filter, update);

                await session.CommitTransactionAsync();

                operationResult.Result = updateResult.IsAcknowledged;
                operationResult.IsModified = updateResult.IsModified();
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.BranchesRepository, ex,
                    "Error in branches repository, couldn't update branch");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.BranchesRepository, abortException, "Failed to abort transaction session");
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
                    logger.LogWarning(LoggingEvents.BranchesRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> UpdateBranchesCitiesAsync()
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                List<City> cities = await repository.Cities.Find(session, Builders<City>.Filter.Empty).ToListAsync();

                IAsyncCursor<Branch> branches = await repository.Branches.FindAsync(session, Builders<Branch>.Filter.Empty);

                List<WriteModel<Branch>> writes = new List<WriteModel<Branch>>();

                while (await branches.MoveNextAsync())
                {
                    foreach (Branch branch in branches.Current)
                    {
                        City city = cities.FirstOrDefault((city) =>
                        {
                            if (city.ServiceStatus == ServiceStatus.NotAvailable || city.ServiceZone == null)
                            {
                                return false;
                            }

                            if (city.ServiceStatus == ServiceStatus.Partial && city.TargetStores?.Any(s => s == branch.StoreId) != true)
                            {
                                return false;
                            }

                            return containsLocation(branch.Location.Coordinates, city.ServiceZone.Coordinates.Exterior.Positions, true);
                        });

                        var filter = Builders<Branch>.Filter.Eq(b => b.Id, branch.Id);
                        var update = Builders<Branch>.Update.Set(b => b.CityId, city?.Id);

                        UpdateOneModel<Branch> updateOneModel = new UpdateOneModel<Branch>(filter, update);

                        writes.Add(updateOneModel);
                    }
                }

                bool updateBranchesResult;

                if (writes.Count > 0)
                {
                    BulkWriteResult<Branch> result = await repository.Branches.BulkWriteAsync(session, writes);

                    await session.CommitTransactionAsync();

                    updateBranchesResult = result.IsAcknowledged && result.IsModifiedCountAvailable && result.ModifiedCount == writes.Count;
                }
                else
                {
                    updateBranchesResult = true;
                }

                operationResult.Result = operationResult.IsModified = updateBranchesResult;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.BranchesRepository, ex,
                    "Error in branches repository, couldn't update branches stores");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.BranchesRepository, abortException, "Failed to abort transaction session");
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
                    logger.LogWarning(LoggingEvents.BranchesRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task MakeBranchesProductsAvailable()
        {
            try
            {
                FilterDefinition<Branch> filter = Builders<Branch>.Filter.Empty;

                UpdateDefinition<Branch> update = Builders<Branch>.Update
                    .Set("BranchProducts.$[].IsAvailable", true)
                    .Set("BranchProducts.$[].Products.$[].IsAvailable", true);

                await repository.Branches.UpdateManyAsync(filter, update);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.BranchesRepository, ex, "Failed to make branches products available");
            }
        }

        private bool containsLocation(GeoJson2DGeographicCoordinates point, IReadOnlyCollection<GeoJson2DGeographicCoordinates> polygon, bool geodesic)
        {
            int size = polygon.Count;

            if (size == 0)
            {
                return false;
            }
            double lat3 = toRadians(point.Latitude);
            double lng3 = toRadians(point.Longitude);
            GeoJson2DGeographicCoordinates prev = polygon.ElementAt(size - 1);
            double lat1 = toRadians(prev.Latitude);
            double lng1 = toRadians(prev.Longitude);
            int nIntersect = 0;
            foreach (GeoJson2DGeographicCoordinates point2 in polygon)
            {
                double dLng3 = wrap(lng3 - lng1, -Math.PI, Math.PI);
                // Special case: point equal to vertex is inside.
                if (lat3 == lat1 && dLng3 == 0)
                {
                    return true;
                }
                double lat2 = toRadians(point2.Latitude);
                double lng2 = toRadians(point2.Longitude);
                // Offset longitudes by -lng1.
                if (intersects(lat1, lat2, wrap(lng2 - lng1, -Math.PI, Math.PI), lat3, dLng3, geodesic))
                {
                    ++nIntersect;
                }
                lat1 = lat2;
                lng1 = lng2;
            }
            return (nIntersect & 1) != 0;
        }

        private bool intersects(double lat1, double lat2, double lng2, double lat3, double lng3, bool geodesic)
        {
            // Both ends on the same side of lng3.
            if ((lng3 >= 0 && lng3 >= lng2) || (lng3 < 0 && lng3 < lng2))
            {
                return false;
            }
            // Point is South Pole.
            if (lat3 <= -Math.PI / 2)
            {
                return false;
            }
            // Any segment end is a pole.
            if (lat1 <= -Math.PI / 2 || lat2 <= -Math.PI / 2 || lat1 >= Math.PI / 2 || lat2 >= Math.PI / 2)
            {
                return false;
            }
            if (lng2 <= -Math.PI)
            {
                return false;
            }
            double linearLat = (lat1 * (lng2 - lng3) + lat2 * lng3) / lng2;
            // Northern hemisphere and point under lat-lng line.
            if (lat1 >= 0 && lat2 >= 0 && lat3 < linearLat)
            {
                return false;
            }
            // Southern hemisphere and point above lat-lng line.
            if (lat1 <= 0 && lat2 <= 0 && lat3 >= linearLat)
            {
                return true;
            }
            // North Pole.
            if (lat3 >= Math.PI / 2)
            {
                return true;
            }
            // Compare lat3 with latitude on the GC/Rhumb segment corresponding to lng3.
            // Compare through a strictly-increasing function (tan() or mercator()) as convenient.
            return geodesic ?
                Math.Tan(lat3) >= tanLatGC(lat1, lat2, lng2, lng3) :
                mercator(lat3) >= mercatorLatRhumb(lat1, lat2, lng2, lng3);
        }

        private double mercatorLatRhumb(double lat1, double lat2, double lng2, double lng3)
        {
            return (mercator(lat1) * (lng2 - lng3) + mercator(lat2) * lng3) / lng2;
        }

        private double mercator(double lat)
        {
            return Math.Log(Math.Tan(lat * 0.5 + Math.PI / 4));
        }

        private double toRadians(double degrees)
        {
            return degrees * Math.PI / 180.0;
        }

        private double wrap(double n, double min, double max)
        {
            return (n >= min && n < max) ? n : (mod(n - min, max - min) + min);
        }

        private double mod(double x, double m)
        {
            return ((x % m) + m) % m;
        }

        private double tanLatGC(double lat1, double lat2, double lng2, double lng3)
        {
            return (Math.Tan(lat1) * Math.Sin(lng2 - lng3) + Math.Tan(lat2) * Math.Sin(lng3)) / Math.Sin(lng2);
        }
    }
}
