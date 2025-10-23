using HumHum.Backend.ApiModels.TransportGeneralAuthority;
using HumHum.Backend.ApiModels.TransportGeneralAuthority.Captains;
using HumHum.Backend.ApiModels.TransportGeneralAuthority.Orders;
using HumHum.Backend.ApiModels.TransportGeneralAuthority.Vehicles;
using HumHum.Backend.DataModels;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class TransportGeneralAuthorityService
    {
        private readonly IHttpClientFactory clientFactory;
        private readonly MongoDatabaseRepository repository;
        private readonly TransportGeneralAuthorityConfig config;
        private readonly JsonSerializerSettings serializerSettings;
        private readonly ILogger<TransportGeneralAuthorityService> logger;

        public TransportGeneralAuthorityService(IHttpClientFactory clientFactory,
            IOptions<MongoConnectionSettings> settings,
            IOptions<TransportGeneralAuthorityConfig> config,
            ILogger<TransportGeneralAuthorityService> logger)
        {
            this.clientFactory = clientFactory;
            this.config = config.Value;
            serializerSettings = new JsonSerializerSettings()
            {
                ContractResolver = new CamelCasePropertyNamesContractResolver(),
                Converters = new List<JsonConverter>()
                {
                    new IsoDateTimeConverter()
                    {
                        Culture = CultureInfo.InvariantCulture,
                        DateTimeFormat = Const.Formats.Html5Date
                    }
                },
                NullValueHandling = NullValueHandling.Ignore,
                MissingMemberHandling = MissingMemberHandling.Ignore
            };
            this.logger = logger;

            repository = new MongoDatabaseRepository(settingsOptions: settings, logger: logger);
        }

        public async Task<TGAApiResponse> RegisterCaptain(Captain captain)
        {
            try
            {
                TGACaptainRegistration model = new TGACaptainRegistration()
                {
                    IdentityNumber = captain.IdNumber,
                    DateOfBirthGregorian = captain.Birthdate.Value.ToString(Const.Formats.Html5Date, CultureInfo.InvariantCulture),
                    MobileNumber = captain.MobileNumber,
                    Email = captain.Email
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "drivers");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode != HttpStatusCode.OK)
                {
                    logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Failed to register captain with mobile number: {0}", captain.MobileNumber);

                    return null;
                }

                TGAApiResponse response = await JsonConvertUtils.DeserializeAsync<TGAApiResponse>(result.Value.response, serializerSettings);

                if (response.Success && response.ResultCode == "success")
                {
                    FilterDefinition<Captain> filter = Builders<Captain>.Filter.Eq(c => c.Id, captain.Id);

                    UpdateDefinition<Captain> update = Builders<Captain>.Update
                        .Set(c => c.SentDataToTGA, true)
                        .Set(c => c.SentToTGADate, DateTime.UtcNow);

                    UpdateResult updateResult = await repository.Captains.UpdateOneAsync(filter, update);

                    if (!updateResult.IsAcknowledged)
                    {
                        logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Failed to save TGA sending of captain to database with mobile number: {0}", captain.MobileNumber);
                    }
                }
                else
                {
                    logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Error from TGA, saving captain data with mobile number: {0} \n and response {1}", captain.MobileNumber, result.Value.response);
                }

                return response;
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.TransportGeneralAuthorityService, ex, "Failed to register captain with mobile number: {0}", captain.MobileNumber);
            }

            return null;
        }

        public async Task<TGAApiResponse> DeleteCaptain(Captain captain)
        {
            try
            {
                TGADeleteCaptain model = new TGADeleteCaptain()
                {
                    IdentityNumber = captain.IdNumber,
                    DateOfBirthGregorian = captain.Birthdate.Value.ToString(Const.Formats.Html5Date, CultureInfo.InvariantCulture),
                    MobileNumber = captain.MobileNumber
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "drivers");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Delete, content);

                if (result?.statusCode != HttpStatusCode.OK)
                {
                    logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Failed to delete captain with mobile number: {0}", captain.MobileNumber);

                    return null;
                }

                TGAApiResponse response = await JsonConvertUtils.DeserializeAsync<TGAApiResponse>(result.Value.response, serializerSettings);

                if (response.Success && response.ResultCode == "success")
                {
                    FilterDefinition<Captain> filter = Builders<Captain>.Filter.Eq(c => c.Id, captain.Id);

                    UpdateDefinition<Captain> update = Builders<Captain>.Update
                        .Set(c => c.DeletedDataFromTGA, true)
                        .Set(c => c.DeletedDataFromTGADate, DateTime.UtcNow);

                    UpdateResult updateResult = await repository.Captains.UpdateOneAsync(filter, update);

                    if (!updateResult.IsAcknowledged)
                    {
                        logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Failed to save TGA deleting of captain to database with mobile number: {0}", captain.MobileNumber);
                    }
                }
                else
                {
                    logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Error from TGA, deleting captain data with mobile number: {0} \n and response {1}", captain.MobileNumber, result.Value.response);
                }

                return response;
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.TransportGeneralAuthorityService, ex, "Failed to delete captain with mobile number: {0}", captain.MobileNumber);
            }

            return null;
        }

        public async Task<TGAApiResponse> RegisterVehicle(Captain captain)
        {
            try
            {
                TGAVehicleInfo model = new TGAVehicleInfo()
                {
                    SequenceNumber = captain.SequenceNumber,
                    Plate = captain.VehicleNumber,
                    PlateType = (int)captain.VehicleLicenseType
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "vehicles");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode != HttpStatusCode.OK)
                {
                    logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Failed to register vehicle with number: {0}", captain.VehicleNumber);

                    return null;
                }

                TGAApiResponse response = await JsonConvertUtils.DeserializeAsync<TGAApiResponse>(result.Value.response, serializerSettings);

                if (response.Success && response.ResultCode == "success")
                {
                    FilterDefinition<Captain> filter = Builders<Captain>.Filter.Eq(c => c.Id, captain.Id);

                    UpdateDefinition<Captain> update = Builders<Captain>.Update
                        .Set(c => c.SentVehicleDataToTGA, true)
                        .Set(c => c.SentVehicleDataToTGADate, DateTime.UtcNow);

                    UpdateResult updateResult = await repository.Captains.UpdateOneAsync(filter, update);

                    if (!updateResult.IsAcknowledged)
                    {
                        logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Failed to save TGA sending of vehicle to database with number: {0}", captain.VehicleNumber);
                    }
                }
                else
                {
                    logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Error from TGA, saving vehicle data with number: {0} \n and response {1}", captain.VehicleNumber, result.Value.response);
                }

                return response;
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.TransportGeneralAuthorityService, ex, "Failed to register vehicle with number: {0}", captain.VehicleNumber);
            }

            return null;
        }

        public async Task<TGAApiResponse> DeleteVehicle(Captain captain)
        {
            try
            {
                TGAVehicleInfo model = new TGAVehicleInfo()
                {
                    SequenceNumber = captain.SequenceNumber,
                    Plate = captain.VehicleNumber,
                    PlateType = (int)captain.VehicleLicenseType
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "vehicles");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Delete, content);

                if (result?.statusCode != HttpStatusCode.OK)
                {
                    logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Failed to delete vehicle with number: {0}", model.Plate);

                    return null;
                }

                TGAApiResponse response = await JsonConvertUtils.DeserializeAsync<TGAApiResponse>(result.Value.response, serializerSettings);

                if (response.Success && response.ResultCode == "success")
                {
                    FilterDefinition<Captain> filter = Builders<Captain>.Filter.Eq(c => c.Id, captain.Id);

                    UpdateDefinition<Captain> update = Builders<Captain>.Update
                        .Set(c => c.DeletedVehicleDataFromTGA, true)
                        .Set(c => c.DeletedVehicleDataFromTGADate, DateTime.UtcNow);

                    UpdateResult updateResult = await repository.Captains.UpdateOneAsync(filter, update);

                    if (!updateResult.IsAcknowledged)
                    {
                        logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Failed to save TGA deleting of vehicle to database with number: {0}", captain.VehicleNumber);
                    }
                }
                else
                {
                    logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Error from TGA, deleting vehicle data with number: {0} \n and response {1}", captain.VehicleNumber, result.Value.response);
                }

                return response;
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.TransportGeneralAuthorityService, ex, "Failed to delete vehicle with number: {0}", captain.VehicleNumber);
            }

            return null;
        }

        public async Task<TGAApiResponse> RegisterOrder(Order order, Captain captain)
        {
            try
            {
                TGAOrderRegistration model = new TGAOrderRegistration()
                {
                    VehicleSequenceNumber = captain.SequenceNumber,
                    DriverIdentityNumber = captain.IdNumber,
                    TripNumber = captain.Id.ToString(),
                    DepartureLatitude = order.PickUpLocation.Location.Coordinates.Latitude,
                    DepartureLongitude = order.PickUpLocation.Location.Coordinates.Longitude,
                    ExpectedDestinationLatitude = order.DropOffLocation.Location.Coordinates.Latitude,
                    ExpectedDestinationLongitude = order.DropOffLocation.Location.Coordinates.Longitude,
                    DepartedWhen = order.PickUpTime.Value.ToString("o")
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "trips");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode != HttpStatusCode.OK)
                {
                    logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Failed to register order with id: {0}", order.Id);

                    return null;
                }

                TGAApiResponse response = await JsonConvertUtils.DeserializeAsync<TGAApiResponse>(result.Value.response, serializerSettings);

                if (response.Success && response.ResultCode == "success")
                {
                    FilterDefinition<Order> filter = Builders<Order>.Filter.Eq(o => o.Id, order.Id);

                    UpdateDefinition<Order> update = Builders<Order>.Update
                        .Set(o => o.SentDataToTGA, true)
                        .Set(o => o.SentToTGADate, DateTime.UtcNow);

                    UpdateResult updateResult = await repository.Orders.UpdateOneAsync(filter, update);

                    if (!updateResult.IsAcknowledged)
                    {
                        logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Failed to save TGA sending of order to database with id: {0}", order.Id);
                    }
                }
                else
                {
                    logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Error from TGA, saving order data with id: {0} \n and response {1}", order.Id, result.Value.response);
                }

                return response;
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.TransportGeneralAuthorityService, ex, "Failed to register order with id: {0}", order.Id);
            }

            return null;
        }

        public async Task<TGAApiResponse> UpdateOrder(Order order)
        {
            try
            {
                TGAOrderUpdate model = new TGAOrderUpdate()
                {
                    ActualDestinationLatitude = order.DropOffLocation.Location.Coordinates.Latitude,
                    ActualDestinationLongitude = order.DropOffLocation.Location.Coordinates.Longitude,
                    ArrivedWhen = order.DropOffTime.Value.ToString("o")
                };

                string url = string.Format(CultureInfo.InvariantCulture, config.ApiUrl, "trips");

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync($"{url}/{order.Id}", HttpMethod.Patch, content);

                if (result?.statusCode != HttpStatusCode.OK)
                {
                    logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Failed to update order with id: {0}", order.Id);

                    return null;
                }

                TGAApiResponse response = await JsonConvertUtils.DeserializeAsync<TGAApiResponse>(result.Value.response, serializerSettings);

                if (response.Success && response.ResultCode == "success")
                {
                    FilterDefinition<Order> filter = Builders<Order>.Filter.Eq(o => o.Id, order.Id);

                    UpdateDefinition<Order> update = Builders<Order>.Update
                        .Set(o => o.SentUpdateDataToTGA, true)
                        .Set(o => o.SentUpdateDataToTGADate, DateTime.UtcNow);

                    UpdateResult updateResult = await repository.Orders.UpdateOneAsync(filter, update);

                    if (!updateResult.IsAcknowledged)
                    {
                        logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Failed to save TGA updating of order to database with id: {0}", order.Id);
                    }
                }
                else
                {
                    logger.LogError(LoggingEvents.TransportGeneralAuthorityService, "Error from TGA, updating order data with id: {0} \n and response {1}", order.Id, result.Value.response);
                }

                return response;
            }
            catch (Exception ex)
            {
                logger.LogError(LoggingEvents.TransportGeneralAuthorityService, ex, "Failed to update order with id: {0}", order.Id);
            }

            return null;
        }

        private async Task<(HttpStatusCode statusCode, string response)?> performRequestAsync(string url, HttpMethod method, HttpContent content)
        {
            try
            {
                using var request = new HttpRequestMessage(method, url);

                request.Headers.TryAddWithoutValidation(name: "app-id", value: config.AppId);
                request.Headers.TryAddWithoutValidation(name: "app-key", value: config.AppKey);
                request.Headers.TryAddWithoutValidation(name: "client-id", value: config.ClientId);

                if (content != null)
                    request.Content = content;

                using var client = clientFactory.CreateClient();

                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead);
                string serverResponse = await response.Content.ReadAsStringAsync();

                bool result = response.IsSuccessStatusCode;

                return new(response.StatusCode, serverResponse);
            }
            catch (Exception ex)
            {
                logger.LogError(eventId: LoggingEvents.TransportGeneralAuthorityService, ex, "Failed transport general authority api call!");
            }

            return null;
        }
    }
}
