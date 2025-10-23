using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver.GeoJsonObjectModel;
using System;

namespace HumHum.Backend.DataModels
{
    [BsonIgnoreExtraElements]
    public class CaptainDispatchInfo
    {
        public ObjectId Id { get; set; }

        public string Token { get; set; }

        public ObjectId? Uid { get; set; }

        public string Language { get; set; }

        public bool EnableNotifications { get; set; }

        public int? CurrentDispatchCount { get; set; }

        public DateTime? SentTime { get; set; }

        public GeoJsonPoint<GeoJson2DGeographicCoordinates> Location { get; set; }

        public DateTime? LastLocationUpdate { get; set; }
    }
}
