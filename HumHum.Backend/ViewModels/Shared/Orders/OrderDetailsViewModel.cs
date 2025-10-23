using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver.GeoJsonObjectModel;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Shared.Orders
{
    [BsonIgnoreExtraElements]
    public class OrderDetailsViewModel
    {
        public ObjectId Id { get; set; }

        public ObjectId ClientId { get; set; }

        public UserProfile Client { get; set; }

        public ObjectId? CaptainId { get; set; }

        public Captain Captain { get; set; }

        public ObjectId? StoreId { get; set; }

        public ObjectId? EmployeeId { get; set; }

        public UserInfo Employee { get; set; }

        public ObjectId? CaptainsCompanyId { get; set; }

        public CompanyInfoViewModel CaptainsCompany { get; set; }

        public string SerialNumber { get; set; }

        public string Products { get; set; }

        public List<CartProduct> Cart { get; set; }

        public string Note { get; set; }

        public decimal ProductsPrice { get; set; }

        public decimal? VatValue { get; set; }

        public decimal DeliveryPrice { get; set; }

        public decimal ServiceFees { get; set; }

        public decimal PlatformFees { get; set; }

        public decimal CaptainPayment { get; set; }

        public decimal? CaptainCompanyPayment { get; set; }

        public CouponUsage Coupon { get; set; }

        public OfferUsage Offer { get; set; }

        public decimal? Wallet { get; set; }

        public decimal NetAmount { get; set; }

        public int Distance { get; set; }

        public string Route { get; set; }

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

        public OrderDispatch OrderDispatch { get; set; }

        public List<UserInfo> CandidateCaptains { get; set; }

        public PaymentMethod? PaymentMethod { get; set; }

        public PaymentDetails PaymentDetails { get; set; }

        public string Invoice { get; set; }

        public OrderCancellation OrderCancellation { get; set; }

        public CaptainOrderDuesStatus CaptainDuesStatus { get; set; }

        public ClientOrderPaymentStatus ClientOrderPaymentStatus { get; set; }

        public CaptainRating CaptainRating { get; set; }

        public ClientRating ClientRating { get; set; }

        public List<OrderChat> OrderChats { get; set; }

        public CaptainPayment OrderCaptainPayment { get; set; }

        public CaptainDue OrderCaptainDue { get; set; }

        public bool SentDataToTGA { get; set; }

        public DateTime? SentToTGADate { get; set; }

        public bool SentUpdateDataToTGA { get; set; }

        public DateTime? SentUpdateDataToTGADate { get; set; }

        public CITCOrderData CITCOrderData { get; set; }

        public decimal? CaptainWallet { get; set; }
    }
}
