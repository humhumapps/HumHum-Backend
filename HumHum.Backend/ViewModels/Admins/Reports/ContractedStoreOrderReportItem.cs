using HumHum.Backend.DataModels;
using HumHum.Backend.ViewModels.Shared;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.ViewModels.Admins.Reports
{
    [BsonIgnoreExtraElements]
    public class ContractedStoreOrderReportItem
    {
        public ObjectId Id { get; set; }

        public ObjectId ClientId { get; set; }

        public UserInfo Client { get; set; }

        public ObjectId? CaptainId { get; set; }

        public UserInfo Captain { get; set; }

        public ObjectId? StoreId { get; set; }

        public ObjectId? BranchId { get; set; }

        public ObjectId? EmployeeId { get; set; }

        public string SerialNumber { get; set; }

        public decimal ProductsPrice { get; set; }

        public decimal DeliveryPrice { get; set; }

        public CouponUsage Coupon { get; set; }

        public OfferUsage Offer { get; set; }

        public decimal? Wallet { get; set; }

        public decimal NetAmount { get; set; }

        public DefinedLocation PickUpLocation { get; set; }

        public DefinedLocation DropOffLocation { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? AcceptanceTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? PickUpTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? DropOffTime { get; set; }

        public OrderStatus OrderStatus { get; set; }

        public PaymentMethod? PaymentMethod { get; set; }

        public PaymentDetails PaymentDetails { get; set; }

        public ClientOrderPaymentStatus ClientOrderPaymentStatus { get; set; }

        public bool IsCashOnlyStore { get; set; }

        public StoreDueSummary StoreDue { get; set; }
    }

    [BsonIgnoreExtraElements]
    public class StoreDueSummary
    {
        public ObjectId Id { get; set; }

        public ObjectId OrderId { get; set; }

        public decimal Amount { get; set; }
    }
}
