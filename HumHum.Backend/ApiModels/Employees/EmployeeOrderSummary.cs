using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.ApiModels.Employees
{
	[BsonIgnoreExtraElements]
    public class EmployeeOrderSummary
    {
        public ObjectId Id { get; set; }

        public string SerialNumber { get; set; }

        public decimal ProductsPrice { get; set; }

        public DefinedLocation PickUpLocation { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime StartTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? ConfirmationTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? AcceptanceTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? DropOffTime { get; set; }

        public OrderStatus OrderStatus { get; set; }
    }
}
