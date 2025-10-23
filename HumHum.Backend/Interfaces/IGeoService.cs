using HumHum.Backend.DataModels;
using HumHum.Backend.Misc;
using MongoDB.Driver.GeoJsonObjectModel;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IGeoService
    {
        Task<DefinedLocation> ReverseGeocodeAsync(GeoJsonPoint<GeoJson2DGeographicCoordinates> location,
            string language = Const.Application.EnglishLanguage);

        Task<int?> GetDistanceAsync(GeoJsonPoint<GeoJson2DGeographicCoordinates> start,
            GeoJsonPoint<GeoJson2DGeographicCoordinates> end, string language = Const.Application.EnglishLanguage);

        Task<string> GetRouteAsync(GeoJsonPoint<GeoJson2DGeographicCoordinates> start,
            GeoJsonPoint<GeoJson2DGeographicCoordinates> end, string language = Const.Application.EnglishLanguage);
    }
}
