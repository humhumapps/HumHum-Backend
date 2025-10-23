using HumHum.Backend.DataModels;
using HumHum.Backend.ViewModels.Shared.Captains;
using Microsoft.Extensions.Logging;
using MongoDB.Driver.GeoJsonObjectModel;
using System;

namespace HumHum.Backend.Misc
{
    public static class GeoUtils
    {
        public static bool IsQualifiedAlternativeCaptain(CaptainOrder firstOrder, CaptainOrder secondOrder, int nearbyPickUpSearchDistance, int nearbyDropOffSearchDistance, ILogger logger)
        {
            if (firstOrder == null || firstOrder.OrderStatus != OrderStatus.AcceptedByCaptain)
            {
                return false;
            }

            int? pickUpDirectDistance = GetDirectDistanceAsync(firstOrder.PickUpLocation.Location, secondOrder.PickUpLocation.Location, logger);

            if (pickUpDirectDistance == null || pickUpDirectDistance > nearbyPickUpSearchDistance)
            {
                return false;
            }

            int? dropOffDirectDistance = GetDirectDistanceAsync(firstOrder.DropOffLocation.Location, secondOrder.DropOffLocation.Location, logger);

            if (dropOffDirectDistance == null || dropOffDirectDistance > nearbyDropOffSearchDistance)
            {
                return false;
            }

            return true;
        }

        public static int? GetDirectDistanceAsync(GeoJsonPoint<GeoJson2DGeographicCoordinates> start,
            GeoJsonPoint<GeoJson2DGeographicCoordinates> end, ILogger logger)
        {
            try
            {
                double theta = start.Coordinates.Longitude - end.Coordinates.Longitude;

                double distance = Math.Sin(deg2rad(deg: start.Coordinates.Latitude)) * Math.Sin(deg2rad(deg: end.Coordinates.Latitude)) + Math.Cos(deg2rad(deg: start.Coordinates.Latitude)) * Math.Cos(deg2rad(deg: end.Coordinates.Latitude)) * Math.Cos(deg2rad(deg: theta));

                distance = Math.Acos(distance);

                distance = rad2deg(distance);

                distance = distance * 60 * 1.1515 * 1.609344 * 1000;

                return (int)distance;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.GeoDistance, ex, "Failed to calculate direct distance");
            }

            return null;
        }

        private static double deg2rad(double deg)
        {
            return (deg * Math.PI / 180.0);
        }

        private static double rad2deg(double rad)
        {
            return (rad / Math.PI * 180.0);
        }
    }
}
