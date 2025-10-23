using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.ViewModels.Shared.Orders
{
    [BsonIgnoreExtraElements]
    public class OrderSummaryViewModel
    {
        public ObjectId Id { get; set; }

        public UserAccount Client { get; set; }

        public ObjectId? CaptainId { get; set; }

        public UserAccount Captain { get; set; }

        public ObjectId? EmployeeId { get; set; }

        public string SerialNumber { get; set; }

        public decimal NetAmount { get; set; }

        public DefinedLocation PickUpLocation { get; set; }

        public DefinedLocation DropOffLocation { get; set; }

        public OrderStatus OrderStatus { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? ConfirmationTime { get; set; }

        public CaptainOrderDuesStatus CaptainDuesStatus { get; set; }

        public ClientOrderPaymentStatus ClientOrderPaymentStatus { get; set; }
    }

    [BsonIgnoreExtraElements]
    public record UserAccount(ObjectId Id, string Name, string MobileNumber);
}
