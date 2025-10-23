using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver.GeoJsonObjectModel;
using Newtonsoft.Json.Linq;
using System;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class GeoService : IGeoService
    {
        private readonly IHttpClientFactory clientFactory;
        private readonly GeoConfiguration configuration;
        private ILogger<GeoService> logger;

        public GeoService(IHttpClientFactory clientFactory, IOptions<GeoConfiguration> configuration, ILogger<GeoService> logger)
        {
            this.clientFactory = clientFactory;
            this.configuration = configuration.Value;
            this.logger = logger;
        }

        public async Task<DefinedLocation> ReverseGeocodeAsync(GeoJsonPoint<GeoJson2DGeographicCoordinates> location,
            string language = Const.Application.EnglishLanguage)
        {
            if (location == null)
            {
                return null;
            }

            string url = string.Format(CultureInfo.InvariantCulture, configuration.ReverseGeoCodingUrl,
                location.Coordinates.Latitude, location.Coordinates.Longitude, language);

            try
            {
                string data = await performRequestAsync(url);

                if (data == null)
                {
                    logger.LogWarning(LoggingEvents.ReverseGeocode,
                        string.Format(CultureInfo.InvariantCulture, "Failed to reverse geocode address! {0} URL Data: {1}",
                        Environment.NewLine, url));

                    return null;
                }

                JObject jsonObject = await Task.Run(() => JObject.Parse(data));

                string result = (string)jsonObject["status"];

                if (result == "OK")
                {
                    var locationAddress = ((JArray)jsonObject["results"])[0];

                    DefinedLocation definedLocation = new DefinedLocation()
                    {
                        PlaceId = (string)locationAddress["place_id"],
                        Name = null,
                        Address = (string)locationAddress["formatted_address"],
                        Image = (string)locationAddress["icon"],
                        Location = location
                    };

                    return definedLocation;
                }
                else
                {
                    throw new Exception(string.Format(CultureInfo.InvariantCulture, "Server Response: {0}", data));
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.GeoDistance, ex,
                    string.Format(CultureInfo.InvariantCulture, "Failed to reverse geocode! {0} URL Data: {1}",
                    Environment.NewLine, url));
            }

            return null;
        }

        public async Task<int?> GetDistanceAsync(GeoJsonPoint<GeoJson2DGeographicCoordinates> start,
            GeoJsonPoint<GeoJson2DGeographicCoordinates> end, string language = Const.Application.EnglishLanguage)
        {
            if (start == null || end == null)
            {
                return null;
            }

            string url = string.Format(CultureInfo.InvariantCulture, configuration.GeoMatrixUrl,
                start.Coordinates.Latitude, start.Coordinates.Longitude, end.Coordinates.Latitude,
                end.Coordinates.Longitude, language);

            try
            {
                string data = await performRequestAsync(url);

                if (data == null)
                {
                    throw new Exception(string.Format(CultureInfo.InvariantCulture, "Failed to calculate Geo distance! {0} URL Data: {1}",
                        Environment.NewLine, url, data));
                }

                JObject jsonObject = await Task.Run(() => JObject.Parse(data));

                string result = (string)jsonObject["status"];

                if (result == "OK")
                {
                    var rows = (JArray)jsonObject["rows"];
                    var elements = (JArray)rows[0]["elements"];
                    var distance = elements[0]["distance"];
                    var distanceValue = (int)distance["value"];

                    return distanceValue;
                }

                throw new Exception(string.Format(CultureInfo.InvariantCulture, "Server Response: {0}", data));
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.GeoDistance, ex,
                    string.Format(CultureInfo.InvariantCulture, "Failed to calculate Geo distance! {0} URL Data: {1}",
                    Environment.NewLine, url));
            }

            int? directDistance = await Task.Run(() =>
            {
                return GeoUtils.GetDirectDistanceAsync(start, end, logger);
            });

            return directDistance;
        }

        public async Task<string> GetRouteAsync(GeoJsonPoint<GeoJson2DGeographicCoordinates> start,
            GeoJsonPoint<GeoJson2DGeographicCoordinates> end, string language = Const.Application.EnglishLanguage)
        {
            if (start == null || end == null)
            {
                return null;
            }

            string url = string.Format(CultureInfo.InvariantCulture, configuration.GeoDirectionsUrl,
                start.Coordinates.Latitude, start.Coordinates.Longitude,
                end.Coordinates.Latitude, end.Coordinates.Longitude, language);

            try
            {
                string data = await performRequestAsync(url);

                JObject jsonObject = await Task.Run(() => JObject.Parse(data));

                string result = (string)jsonObject["status"];

                if (result == "OK")
                {
                    var routes = (JArray)jsonObject["routes"];
                    string routePolyline = (string)routes[0]["overview_polyline"]["points"];

                    return routePolyline;
                }

                throw new Exception(string.Format(CultureInfo.InvariantCulture, "Server Response: {0}", data));
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.GeoDistance, ex,
                    string.Format(CultureInfo.InvariantCulture, "Failed to get route! {0} URL Data: {1}",
                    Environment.NewLine, url));
            }

            return null;
        }

        private async Task<string> performRequestAsync(string url)
        {
            string serverResponse = null;

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, url);

                using var client = clientFactory.CreateClient();

                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead);

                if (response.StatusCode == HttpStatusCode.OK)
                {
                    serverResponse = await response.Content.ReadAsStringAsync();
                }
                else
                {
                    logger.LogWarning(LoggingEvents.GeoServiceRequest,
                        string.Format(CultureInfo.InvariantCulture, "Failed to make Geo service request {0} Request URL: {1}",
                        Environment.NewLine, url));

                    serverResponse = null;
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.GeoServiceRequest, ex, "Failed to make Geo service request!");
            }

            return serverResponse;
        }
    }
}
