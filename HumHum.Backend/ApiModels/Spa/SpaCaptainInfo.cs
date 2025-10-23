using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver.GeoJsonObjectModel;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Spa
{
    [BsonIgnoreExtraElements]
    public class SpaCaptainInfo
    {
        public ObjectId Id { get; set; }

        public SpaCompanyInfo Company { get; set; }

        public List<ObjectId> CurrentOrders { get; set; }

        public string Name { get; set; }

        public string MobileNumber { get; set; }

        public double Rating { get; set; }

        public string ProfilePhoto { get; set; }

        public GeoJsonPoint<GeoJson2DGeographicCoordinates> Location { get; set; }

        public DateTime? LastLocationUpdate { get; set; }

        public bool HasSalary { get; set; }
    }
}
