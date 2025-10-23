using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Clients;
using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Clients.Controllers
{
    [Area("Clients")]
    [Authorize(AuthenticationSchemes = Global.ClientsScheme, Policy = Global.ClientPolicy, Roles = Global.ClientRole)]
    public class AddressesController : Controller
    {
        private readonly IDatabaseRepository<Client> clientsRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public AddressesController(IDatabaseRepository<Client> clientsRepository, IAccountService accountService,
            IStringLocalizer<SharedResource> localizer)
        {
            this.clientsRepository = clientsRepository;
            this.accountService = accountService;
            this.localizer = localizer;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<JsonResult> GetServiceZones([FromServices] IDatabaseRepository<City> citiesRepositories)
        {
            FilterDefinition<City> filter = Builders<City>.Filter.Where(c => c.ServiceStatus != ServiceStatus.NotAvailable
                && c.ServiceZone != null);

            ProjectionDefinition<City, CityServiceZone> projection = Builders<City>.Projection.As<CityServiceZone>();

            List<CityServiceZone> serviceZones = await citiesRepositories.GetManyAsAsync(filter, projection);

            ApiResponse apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                ArrayData = serviceZones
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> AddAddress([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] AddAddressModel Model, [FromServices] IDatabaseRepository<Client> clientsRepository,
            [FromServices] IAccountService accountService,
            [FromServices] IDatabaseRepository<City> citiesRepository,
            [FromServices] IStringLocalizer<SharedResource> localizer)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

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

            FilterDefinition<City> cityFilter = Builders<City>.Filter.Ne(c => c.ServiceZone, null) & Builders<City>.Filter.GeoIntersects(c => c.ServiceZone, Model.Location);

            City city = await citiesRepository.GetOneAsync(cityFilter);

            if (city == null || city.ServiceStatus == ServiceStatus.NotAvailable)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.LocationOutsideServiceZone,
                    Messages = new List<string>() { localizer["errorOutsideServiceZone"] }
                };

                return new JsonResult(apiResponse);
            }

            SavedAddress address = new SavedAddress()
            {
                Id = ObjectId.GenerateNewId(),
                AddressType = Model.AddressType,
                OtherAddressType = Model.OtherAddressType,
                Address = Model.Address,
                Location = Model.Location,
                Description = Model.Description
            };

            UpdateDefinition<Client> update = Builders<Client>.Update.Push(c => c.SavedAddresses, address);

            DatabaseOperationResult operationResult = await clientsRepository.FindAndUpdateOneAsync(filter, update);

            if (operationResult.Result && operationResult.IsModified)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = operationResult.Data,
                    Values = new Dictionary<string, object> {
                        { Parameters.SavedAddress , address }
                    }
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new List<string>() { localizer["errorGeneral"] }
                };
            }

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> UpdateAddress([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] UpdateAddressModel Model,
            [FromServices] IDatabaseRepository<Client> clientsRepository,
            [FromServices] IAccountService accountService,
            [FromServices] IDatabaseRepository<City> citiesRepository,
            [FromServices] IStringLocalizer<SharedResource> localizer)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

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

            FilterDefinition<City> cityFilter = Builders<City>.Filter.Ne(c => c.ServiceZone, null) & Builders<City>.Filter.GeoIntersects(c => c.ServiceZone, Model.Location);

            City city = await citiesRepository.GetOneAsync(cityFilter);

            if (city == null || city.ServiceStatus == ServiceStatus.NotAvailable)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.LocationOutsideServiceZone,
                    Messages = new List<string>() { localizer["errorOutsideServiceZone"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId addressId = new ObjectId(Model.Id);

            SavedAddress address = new SavedAddress()
            {
                Id = addressId,
                AddressType = Model.AddressType,
                OtherAddressType = Model.OtherAddressType,
                Address = Model.Address,
                Location = Model.Location,
                Description = Model.Description
            };

            filter = c => c.Id == client.Id && c.SavedAddresses.Any(a => a.Id == addressId);

            UpdateDefinition<Client> update = Builders<Client>.Update.Set(c => c.SavedAddresses[-1], address);

            DatabaseOperationResult operationResult = await clientsRepository.FindAndUpdateOneAsync(filter, update);

            if (operationResult.Result && operationResult.IsModified)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = operationResult.Data
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new List<string>() { localizer["errorGeneral"] }
                };
            }

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> DeleteAddress([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromForm][DatabaseObjectId(true)] string addressId, [FromServices] IDatabaseRepository<Client> clientsRepository,
            [FromServices] IAccountService accountService, [FromServices] IStringLocalizer<SharedResource> localizer)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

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

            ObjectId addressObjectId = new ObjectId(addressId);

            filter = c => c.Id == client.Id;

            UpdateDefinition<Client> update = Builders<Client>.Update.PullFilter(c => c.SavedAddresses, a => a.Id == addressObjectId);

            DatabaseOperationResult operationResult = await clientsRepository.FindAndUpdateOneAsync(filter, update);

            if (operationResult.Result && operationResult.IsModified)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = operationResult.Data
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new List<string>() { localizer["errorGeneral"] }
                };
            }

            return new JsonResult(apiResponse);
        }
    }
}
