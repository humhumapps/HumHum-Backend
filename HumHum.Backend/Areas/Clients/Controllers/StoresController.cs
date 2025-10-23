using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Clients;
using HumHum.Backend.ApiModels.Clients.Orders;
using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Admins;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.GeoJsonObjectModel;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Clients.Controllers
{
    [Area("Clients")]
    public class StoresController : Controller
    {
        [HttpGet]
        public async Task<JsonResult> GetStoresCategories([FromServices] IDatabaseRepository<StoreCategory> repository)
        {
            FilterDefinition<StoreCategory> filter = Builders<StoreCategory>.Filter.Eq(sc => sc.IsActive, true);

            List<StoreCategory> categories = await repository.GetManyAsync(filter);

            ApiResponse apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                ArrayData = categories
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        public async Task<JsonResult> GetStores([FromBody] FetchStoresModel Model,
            [FromServices] IRedisStorageRepository settingsRepository,
            [FromServices] IStoresRepository repository,
            [FromServices] IStringLocalizer<SharedResource> localizer)
        {
            ApiResponse apiResponse;

            if (!ModelState.IsValid)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new List<string>() { localizer["errorInvalidInput"] }
                };

                return new JsonResult(apiResponse);
            }

            string key = new ExpressionFieldDefinition<Branch, GeoJsonPoint<GeoJson2DGeographicCoordinates>>(b => b.Location).RenderField();

            string distanceField = new ExpressionFieldDefinition<BranchModel, double>(b => b.Distance).RenderField();

            int searchDistance = (int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.StoresSearchDistance), 15000);

            var options = new GeoNearOptions()
            {
                near = new Coordinates2D() { Coordinates = new double[] { Model.Longitude, Model.Latitude }, Type = "Point" },
                maxDistance = searchDistance,
                key = key,
                distanceField = distanceField
            };

            FilterDefinition<BranchModel> storesFilter = Builders<BranchModel>.Filter.Where(b => b.Store.IsActive);

            if (!string.IsNullOrWhiteSpace(Model.CategoryId))
            {
                bool isValid = ObjectId.TryParse(Model.CategoryId, out ObjectId categoryObjectId);

                if (isValid)
                {
                    //FilterDefinition<ObjectId> filterDefinition = Builders<ObjectId>.Filter.Eq(s)

                    storesFilter &= new ExpressionFilterDefinition<BranchModel>(sc => sc.Store.Categories.Any(s => s == categoryObjectId));
                    //storesFilter = Builders<BranchModel>.Filter.ElemMatch(s => s.Store.Categories, s => s == categoryObjectId);
                }
            }

            if (!string.IsNullOrWhiteSpace(Model.Search))
            {
                FilterDefinition<BranchModel> storeNameFilter = Builders<BranchModel>.Filter.Where(s => s.Store.ArabicName.Contains(Model.Search)
                    || s.Store.EnglishName.Contains(Model.Search));

                storesFilter &= storeNameFilter;
            }

            int page = Model.Page ?? 1;

            (long count, IReadOnlyList<BranchModel> branches) results = await repository
                .GetBranchesAsync(page, Application.DefaultApiPageSize, options, storesFilter, Model.ClientId, null);

            int pages = (int)(((results.count - 1) / Application.DefaultApiPageSize) + 1);
            int currentPage = page > pages ? pages : page;

            PaginationModel<BranchModel> model = new PaginationModel<BranchModel>(currentPage,
                Application.DefaultApiPageSize, results.count, results.branches);

            apiResponse = new ApiResponse()
            {
                Code = ApiCodes.Success,
                Data = model
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [Authorize(AuthenticationSchemes = Global.ClientsScheme, Policy = Global.ClientPolicy, Roles = Global.ClientRole)]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> GetStoresForClient([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] FetchStoresModel Model,
            [FromServices] IClientsAccountsService clientsRepository,
            [FromServices] IAccountService accountService,
            [FromServices] IRedisStorageRepository settingsRepository,
            [FromServices] IStoresRepository repository,
            [FromServices] IStringLocalizer<SharedResource> localizer)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            ClientWithOrders clientWithOrders = await clientsRepository.GetClientWithTodayOrders(uid);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(clientWithOrders);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            string key = new ExpressionFieldDefinition<Branch, GeoJsonPoint<GeoJson2DGeographicCoordinates>>(b => b.Location).RenderField();

            string distanceField = new ExpressionFieldDefinition<BranchModel, double>(b => b.Distance).RenderField();

            int searchDistance = (int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.StoresSearchDistance), 15000);

            var options = new GeoNearOptions()
            {
                near = new Coordinates2D() { Coordinates = new double[] { Model.Longitude, Model.Latitude }, Type = "Point" },
                maxDistance = searchDistance,
                key = key,
                distanceField = distanceField
            };

            FilterDefinition<BranchModel> storesFilter = Builders<BranchModel>.Filter.Where(b => b.Store.IsActive);

            if (!string.IsNullOrWhiteSpace(Model.CategoryId))
            {
                bool isValid = ObjectId.TryParse(Model.CategoryId, out ObjectId categoryObjectId);

                if (isValid)
                {
                    //FilterDefinition<ObjectId> filterDefinition = Builders<ObjectId>.Filter.Eq(s)

                    storesFilter &= new ExpressionFilterDefinition<BranchModel>(sc => sc.Store.Categories.Any(s => s == categoryObjectId));
                    //storesFilter = Builders<BranchModel>.Filter.ElemMatch(s => s.Store.Categories, s => s == categoryObjectId);
                }
            }

            if (!string.IsNullOrWhiteSpace(Model.Search))
            {
                FilterDefinition<BranchModel> storeNameFilter = Builders<BranchModel>.Filter.Where(s => s.Store.ArabicName.Contains(Model.Search)
                    || s.Store.EnglishName.Contains(Model.Search));

                storesFilter &= storeNameFilter;
            }

            int page = Model.Page ?? 1;

            (long count, IReadOnlyList<BranchModel> branches) results = await repository
                .GetBranchesAsync(page, Application.DefaultApiPageSize, options, storesFilter, Model.ClientId, clientWithOrders.Orders);

            int pages = (int)(((results.count - 1) / Application.DefaultApiPageSize) + 1);
            int currentPage = page > pages ? pages : page;

            PaginationModel<BranchModel> model = new PaginationModel<BranchModel>(currentPage,
                Application.DefaultApiPageSize, results.count, results.branches);

            apiResponse = new ApiResponse()
            {
                Code = ApiCodes.Success,
                Data = model
            };

            return new JsonResult(apiResponse);
        }

        [HttpGet]
        public async Task<JsonResult> GetNearestBranch([DatabaseObjectId(true)] string storeId,
            [Range(-90d, 90d)] double latitude,
            [Range(-180d, 180d)] double longitude,
            [FromServices] IRedisStorageRepository settingsRepository,
            [FromServices] IStoresRepository repository,
            [FromServices] IStringLocalizer<SharedResource> localizer)
        {
            ApiResponse apiResponse;

            if (!ModelState.IsValid)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new List<string>() { localizer["errorInvalidInput"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId storeObjectId = new ObjectId(storeId);

            string key = new ExpressionFieldDefinition<Branch, GeoJsonPoint<GeoJson2DGeographicCoordinates>>(b => b.Location).RenderField();

            string distanceField = new ExpressionFieldDefinition<BranchModel, double>(b => b.Distance).RenderField();

            int searchDistance = (int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.StoresSearchDistance), 15000);

            var options = new GeoNearOptions()
            {
                near = new Coordinates2D() { Coordinates = new double[] { longitude, latitude }, Type = "Point" },
                maxDistance = searchDistance,
                key = key,
                distanceField = distanceField
            };

            BranchModel branch = await repository.GetNearestBranchAsync(storeObjectId, options);

            if (branch != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = branch
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.NoNearbyBranchWasFound,
                    Messages = new List<string>() { localizer["errorNoNearbyBranchWasFound"] },
                };
            }

            return new JsonResult(apiResponse);
        }
    }
}
