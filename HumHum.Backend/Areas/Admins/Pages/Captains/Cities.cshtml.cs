using Hangfire;
using HumHum.Backend.ApiModels.CITC;
using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.Services;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Captains;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.GeoJsonObjectModel;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages.Captains
{
    public class CitiesModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<City> repository;
        private readonly IStringLocalizer<SharedResource> localizer;

        public GeoConfiguration GeoConfiguration { get; set; }

        [BindProperty]
        public AddCityViewModel AddCityViewModel { get; set; }

        [BindProperty]
        public EditCityViewModel EditCityViewModel { get; set; }

        public List<City> Cities { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public CitiesModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<City> repository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.repository = repository;
            this.localizer = localizer;

            var claims = httpContext.HttpContext.User;

            LoggedInAdmin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Const.Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Const.Parameters.PhotoUrl).Value,
            };
        }

        public async Task<IActionResult> OnGet([FromServices] IOptions<GeoConfiguration> geoConfiguration)
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.CitiesPermission);

            if (isAuthorized != true)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorUnAuthorizedAccess"],
                    TargetArea = "Admins",
                    TargetPage = "/Account/Logout"
                };

                return RedirectToPage(pageName: "/Message", routeValues: messageModel);
            }

            GeoConfiguration = geoConfiguration.Value;

            Cities = await repository.GetAllAsync();

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider,
            [FromServices] IBranchesRepository branchesRepository)
        {
            var validationContext = new ValidationContext(AddCityViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            GeoJsonPolygon<GeoJson2DGeographicCoordinates> serviceZone;
            List<ObjectId> targetStores;

            if (AddCityViewModel.ServiceStatus != ServiceStatus.NotAvailable)
            {
                double[][] polygonPoints = await JsonConvertUtils.DeserializeOrDefaultAsync<double[][]>(AddCityViewModel.ServiceZone);

                if (polygonPoints == null)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                        { "errorServiceZoneRequired", localizer["errorServiceZoneRequired"] }
                    };

                    return new JsonResult(response);
                }

                if (polygonPoints.Length < 3)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                        { "errorServiceZoneMinimumPoints", localizer["errorServiceZoneMinimumPoints"] }
                    };

                    return new JsonResult(response);
                }

                List<GeoJson2DGeographicCoordinates> coordinates = polygonPoints.Select(coordinates => new GeoJson2DGeographicCoordinates(latitude: coordinates[0], longitude: coordinates[1])).ToList();

                coordinates.Add(coordinates.First());

                serviceZone = GeoJson.Polygon(coordinates.ToArray());
                targetStores = AddCityViewModel.TargetStores?.Select(s => ObjectId.Parse(s)).ToList();
            }
            else
            {
                serviceZone = null;
                targetStores = null;
            }

            if (serviceZone != null)
            {
                FilterDefinition<City> intersectionFilter = Builders<City>.Filter.GeoIntersects(c => c.ServiceZone, serviceZone);

                City intersectedCity = await repository.GetOneAsync(intersectionFilter);

                if (intersectedCity != null)
                {
                    string errorMessage = string.Format(localizer["errorServiceZonesIntersection"], intersectedCity.ArabicName, intersectedCity.EnglishName);

                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                        { "errorServiceZonesIntersection", errorMessage }
                    };

                    return new JsonResult(response);
                }
            }

            City city = new City()
            {
                CITCRegionId = AddCityViewModel.CITCRegionId,
                CITCCityId = AddCityViewModel.CITCCityId,
                ArabicName = AddCityViewModel.ArabicName,
                EnglishName = AddCityViewModel.EnglishName,
                ServiceStatus = AddCityViewModel.ServiceStatus,
                ServiceZone = serviceZone,
                TargetStores = targetStores
            };

            DatabaseOperationResult operationResult = await repository.InsertOneAsync(city);

            if (operationResult.Result)
            {
                BackgroundJob.Enqueue(() => branchesRepository.UpdateBranchesCitiesAsync());

                response.Result = true;

                return new JsonResult(response);
            }
            else
            {
                MongoWriteException ex = operationResult.Error as MongoWriteException;

                string innerException = ex?.InnerException?.ToString() ?? "";

                KeyValuePair<string, string> errorMessage;

                if (innerException.IndexOf(City.ArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(City.ArabicName), localizer["errorDuplicateCityArabicName"].Value);
                }
                else if (innerException.IndexOf(City.EnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddCityViewModel.EnglishName), localizer["errorDuplicateCityEnglishName"].Value);
                }
                else
                {
                    errorMessage = new("errorGeneral", localizer["errorGeneral"].Value);
                }

                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { errorMessage }
                };

                return new JsonResult(response);
            }
        }

        public async Task<JsonResult> OnPostEdit([FromServices] IServiceProvider serviceProvider,
            [FromServices] IBranchesRepository branchesRepository)
        {
            var validationContext = new ValidationContext(EditCityViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId cityId = new ObjectId(EditCityViewModel.Id);

            Expression<Func<City, bool>> filter = c => c.Id == cityId;

            City city = await repository.GetOneAsync(filter);

            if (city == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCityNotFound" , localizer["errorCityNotFound"].Value }
                };

                return new JsonResult(response);
            }

            GeoJsonPolygon<GeoJson2DGeographicCoordinates> serviceZone;
            List<ObjectId> targetStores;

            if (EditCityViewModel.ServiceStatus != ServiceStatus.NotAvailable)
            {
                double[][] polygonPoints = await JsonConvertUtils.DeserializeOrDefaultAsync<double[][]>(EditCityViewModel.ServiceZone);

                if (polygonPoints == null)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                        { "errorServiceZoneRequired", localizer["errorServiceZoneRequired"] }
                    };

                    return new JsonResult(response);
                }

                if (polygonPoints.Length < 3)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                        { "errorServiceZoneMinimumPoints", localizer["errorServiceZoneMinimumPoints"] }
                    };

                    return new JsonResult(response);
                }

                List<GeoJson2DGeographicCoordinates> coordinates = polygonPoints.Select(coordinates => new GeoJson2DGeographicCoordinates(latitude: coordinates[0], longitude: coordinates[1])).ToList();

                coordinates.Add(coordinates.First());

                serviceZone = GeoJson.Polygon(coordinates.ToArray());
                targetStores = EditCityViewModel.TargetStores?.Select(s => ObjectId.Parse(s)).ToList();
            }
            else
            {
                serviceZone = null;
                targetStores = null;
            }

            if (serviceZone != null)
            {
                FilterDefinition<City> intersectionFilter = Builders<City>.Filter.Ne(c => c.Id, city.Id) & Builders<City>.Filter.GeoIntersects(c => c.ServiceZone, serviceZone);

                City intersectedCity = await repository.GetOneAsync(intersectionFilter);

                if (intersectedCity != null)
                {
                    string errorMessage = string.Format(localizer["errorServiceZonesIntersection"], intersectedCity.ArabicName, intersectedCity.EnglishName);

                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                        { "errorServiceZonesIntersection", errorMessage }
                    };

                    return new JsonResult(response);
                }
            }

            var update = Builders<City>.Update
                .Set(c => c.CITCRegionId, EditCityViewModel.CITCRegionId)
                .Set(c => c.CITCCityId, EditCityViewModel.CITCCityId)
                .Set(c => c.ArabicName, EditCityViewModel.ArabicName)
                .Set(c => c.EnglishName, EditCityViewModel.EnglishName)
                .Set(c => c.ServiceStatus, EditCityViewModel.ServiceStatus)
                .Set(c => c.ServiceZone, serviceZone)
                .Set(c => c.TargetStores, targetStores);

            DatabaseOperationResult operationResult = await repository.UpdateOneAsync(filter, update);

            if (operationResult.Result)
            {
                BackgroundJob.Enqueue(() => branchesRepository.UpdateBranchesCitiesAsync());

                response.Result = true;

                return new JsonResult(response);
            }
            else
            {
                MongoWriteException ex = operationResult.Error as MongoWriteException;

                string innerException = ex?.InnerException?.ToString() ?? "";

                KeyValuePair<string, string> errorMessage;

                if (innerException.IndexOf(City.ArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditCityViewModel.ArabicName), localizer["errorDuplicateCityArabicName"].Value);
                }
                else if (innerException.IndexOf(City.EnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditCityViewModel.EnglishName), localizer["errorDuplicateCityEnglishName"].Value);
                }
                else
                {
                    errorMessage = new("errorGeneral", localizer["errorGeneral"].Value);
                }

                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { errorMessage }
                };

                return new JsonResult(response);
            }
        }

        public async Task<IActionResult> OnPostDelete([FromForm] string Id,
            [FromServices] IDeletionTransactionalRepository deletionRepository,
            [FromServices] IBranchesRepository branchesRepository)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorCityNotFound"],
                TargetArea = "Admins",
                TargetPage = "Captains/Cities"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId cityId = new ObjectId(Id);

            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("_id", cityId);

            bool doesExist = await repository.CountAsync(filter) > 0;

            if (!doesExist)
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            DatabaseOperationResult operationResult = await deletionRepository.DeleteAsync<City>(filter);

            if (operationResult.Result)
            {
                BackgroundJob.Enqueue(() => branchesRepository.UpdateBranchesCitiesAsync());

                return RedirectToPage("/Captains/Cities", new { area = "Admins" });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }

        public async Task<JsonResult> OnGetCITCRegions([FromServices] CITCService citcService, [FromQuery] string search, [FromQuery] string id = null)
        {
            CITCApiResponse<List<CITCDataItem>> apiResponse = await citcService.LookupData(CITCService.RegionsListEndpoint);

            if (apiResponse == null || !apiResponse.Status)
            {
                return new JsonResult("[]");
            }

            List<CITCDataItem> regions;

            if (!string.IsNullOrWhiteSpace(id))
            {
                regions = apiResponse.Data.Where(r => r.Id == id).ToList();
            }
            else if (!string.IsNullOrEmpty(search))
            {
                regions = apiResponse.Data.Where(r => r.NameAr.Contains(search)
                    || r.NameEn.Contains(search, StringComparison.InvariantCultureIgnoreCase)).ToList();
            }
            else
            {
                regions = apiResponse.Data;
            }

            return new JsonResult(regions);
        }

        public async Task<JsonResult> OnGetCITCCities([FromServices] CITCService citcService,
            [FromQuery] string search, [FromQuery] string regionId, [FromQuery] string id)
        {
            if (string.IsNullOrWhiteSpace(regionId))
            {
                return new JsonResult("[]");
            }

            CITCApiResponse<List<CITCDataItem>> apiResponse = await citcService.LookupCities(regionId);

            if (apiResponse == null || !apiResponse.Status)
            {
                return new JsonResult("[]");
            }

            List<CITCDataItem> cities;

            if (!string.IsNullOrWhiteSpace(id))
            {
                cities = apiResponse.Data.Where(c => c.Id == id).ToList();
            }
            else if (!string.IsNullOrEmpty(search))
            {
                cities = apiResponse.Data.Where(c => c.NameAr.Contains(search)
                    || c.NameEn.Contains(search, StringComparison.InvariantCultureIgnoreCase)).ToList();
            }
            else
            {
                cities = apiResponse.Data;
            }

            return new JsonResult(cities);
        }

        public async Task<JsonResult> OnGetStores([FromServices] IDatabaseRepository<Store> storesRepository,
            [FromQuery] string search, [FromQuery] int page, [FromQuery] int pageSize, [FromQuery] string lang = Const.Application.ArabicLanguage)
        {
            Expression<Func<Store, bool>> storesFilter;

            if (string.IsNullOrWhiteSpace(search))
            {
                storesFilter = s => true;
            }
            else
            {
                storesFilter = s => s.ArabicName.Contains(search) || s.EnglishName.Contains(search);
            }

            ProjectionDefinition<Store, Store> projection = Builders<Store>.Projection
                .Include(s => s.ArabicName)
                .Include(s => s.EnglishName);

            (long count, IReadOnlyList<Store> documents) stores = await storesRepository
                .GetManyAsync(page, pageSize, storesFilter, projection);

            double pagesCount = stores.count / pageSize;

            bool more = page < Math.Ceiling(pagesCount);

            Func<Store, PaginationItem> expression;

            if (lang == Const.Application.ArabicLanguage)
            {
                expression = s => new PaginationItem()
                {
                    Id = s.Id,
                    Text = s.ArabicName
                };
            }
            else
            {
                expression = s => new PaginationItem()
                {
                    Id = s.Id,
                    Text = s.EnglishName
                };
            }

            PaginationModel model = new PaginationModel()
            {
                Results = stores.documents.Select(expression),
                Pagination = new Dictionary<string, bool>
                {
                    { "more" , more }
                }
            };

            return new JsonResult(model);
        }

        public async Task<JsonResult> OnGetSelectedStores([FromServices] IDatabaseRepository<Store> storesRepository,
            [FromQuery] string selectedStores, string lang = Const.Application.ArabicLanguage)
        {
            List<ObjectId> selectedStoresIds = await JsonConvertUtils.DeserializeAsync<List<ObjectId>>(selectedStores)
                ?? new List<ObjectId>();

            FilterDefinition<Store> storesFilter = Builders<Store>.Filter.In(s => s.Id, selectedStoresIds);

            Expression<Func<Store, PaginationItem>> expression;

            if (lang == Const.Application.ArabicLanguage)
            {
                expression = s => new PaginationItem()
                {
                    Id = s.Id,
                    Text = s.ArabicName
                };
            }
            else
            {
                expression = s => new PaginationItem()
                {
                    Id = s.Id,
                    Text = s.EnglishName
                };
            }

            ProjectionDefinition<Store, PaginationItem> projection = Builders<Store>.Projection.Expression(expression);

            List<PaginationItem> stores = await storesRepository.GetManyAsAsync(storesFilter, projection);

            return new JsonResult(stores);
        }
    }
}
