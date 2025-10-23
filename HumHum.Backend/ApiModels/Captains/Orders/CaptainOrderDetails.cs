using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Captains.Orders
{
    [BsonIgnoreExtraElements]
    public class CaptainOrderDetails
    {
        public ObjectId Id { get; set; }

        //public ObjectId ClientId { get; set; }

        public UserDetails Client { get; set; }

        public ObjectId? CaptainId { get; set; }

        public ObjectId? StoreId { get; set; }

        public ObjectId? EmployeeId { get; set; }

        public string SerialNumber { get; set; }

        public OrderType OrderType { get; set; }

        public string Products { get; set; }

        public List<CartProduct> Cart { get; set; }

        public string Note { get; set; }

        public decimal ProductsPrice { get; set; }

        public decimal CaptainPayment { get; set; }

        public CouponUsage Coupon { get; set; }

        public OfferUsage Offer { get; set; }

        public decimal? Wallet { get; set; }

        public decimal NetAmount { get; set; }

        public int Distance { get; set; }

        public string Route { get; set; }

        public DefinedLocation PickUpLocation { get; set; }

        public DefinedLocation DropOffLocation { get; set; }

        public OrderStatus OrderStatus { get; set; }

        public PaymentMethod? PaymentMethod { get; set; }

        public List<OrderInvoice> Invoices { get; set; }

        public bool PayToStore { get; set; }

        public bool CollectPaymentFromClient { get; set; }
    }
}
