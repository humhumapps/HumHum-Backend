using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver.GeoJsonObjectModel;
using System;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    [BsonIgnoreExtraElements]
    public class ClientOrderSummary
    {
        public ObjectId Id { get; set; }

        public string SerialNumber { get; set; }

        public OrderType OrderType { get; set; }

        public decimal NetAmount { get; set; }

        public decimal ProductsPrice { get; set; }

        public decimal DeliveryPrice { get; set; }

        public int Distance { get; set; }

        public DefinedLocation PickUpLocation { get; set; }

        public DefinedLocation DropOffLocation { get; set; }

        public GeoJsonPoint<GeoJson2DGeographicCoordinates> CaptainLocation { get; set; }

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

        public PaymentMethod? PaymentMethod { get; set; }

        public bool ClientDidRate { get; set; }
    }
}
