using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver.GeoJsonObjectModel;
using System;

namespace HumHum.Backend.ApiModels.Spa
{
    [BsonIgnoreExtraElements]
    public class SpaOrderInfo
    {
        public ObjectId Id { get; set; }

        public string SerialNumber { get; set; }

        public string Route { get; set; }

        public DefinedLocation PickUpLocation { get; set; }

        public DefinedLocation DropOffLocation { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime StartTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? ConfirmationTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? AcceptanceTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? PickUpTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? DropOffTime { get; set; }

        public OrderStatus OrderStatus { get; set; }
    }
}
