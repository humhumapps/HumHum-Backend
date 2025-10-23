using HumHum.Backend.ViewModels.Admins.Stores;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.DataModels
{
    [BsonIgnoreExtraElements]
    public class OrderViewModel
    {
        public ProfileData Client { get; set; }

        public ProfileData Captain { get; set; }

        public StoreDataViewModel Store { get; set; }

        public string SerialNumber { get; set; }

        public decimal NetAmount { get; set; }

        public decimal ServiceFees { get; set; }

        public decimal TaxesPercentage { get; set; }

        public decimal TaxesValue { get; set; }

        public decimal TotalPrice { get; set; }

        public string Products { get; set; }

        public string Notes { get; set; }

        public int Distance { get; set; }

        public string Route { get; set; }

        public DefinedLocation PickUpLocation { get; set; }

        public DefinedLocation DropOffLocation { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime StartTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime RequestTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime AcceptanceTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime ArrivalTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime PickUpTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime DropOffTime { get; set; }

        public OrderStatus OrderStatus { get; set; }

        public PaymentMethod PaymentMethod { get; set; }
    }

    [BsonIgnoreExtraElements]
    public record ProfileData(ObjectId Id, string Name, string MobileNumber, string ProfilePhoto);
}
