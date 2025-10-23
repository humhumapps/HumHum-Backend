using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver.GeoJsonObjectModel;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Shared.Captains
{
    [BsonIgnoreExtraElements]
    public class AlternativeCaptain
    {
        public ObjectId Id { get; set; }

        public List<ObjectId> CurrentOrders { get; set; }


        public List<CaptainOrder> Orders { get; set; }

        //public CaptainOrder FirstOrder { get; set; }

        public string Token { get; set; }

        public ObjectId? Uid { get; set; }

        public string Language { get; set; }

        public bool EnableNotifications { get; set; }

        public GeoJsonPoint<GeoJson2DGeographicCoordinates> Location { get; set; }

        public DateTime? LastLocationUpdate { get; set; }
    }
}
