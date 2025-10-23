using HumHum.Backend.ApiModels.Captains;
using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver.GeoJsonObjectModel;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    [BsonIgnoreExtraElements]
    public class ClientOrderDetails
    {
        public ObjectId Id { get; set; }

        public ObjectId ClientId { get; set; }

        public CaptainsDetails Captain { get; set; }

        public ObjectId? StoreId { get; set; }

        public StoreModel Store { get; set; }

        public ObjectId? EmployeeId { get; set; }

        public string SerialNumber { get; set; }

        public OrderType OrderType { get; set; }

        public string Products { get; set; }

        public List<CartProduct> Cart { get; set; }

        public string Note { get; set; }

        public decimal ProductsPrice { get; set; }

        public decimal DeliveryPrice { get; set; }

        public decimal TaxesPercentage { get; set; }

        public decimal TaxesValue { get; set; }

        public CouponUsage Coupon { get; set; }

        public OfferUsage Offer { get; set; }

        public decimal? Wallet { get; set; }

        public decimal NetAmount { get; set; }

        public int Distance { get; set; }

        public string Route { get; set; }

        public DefinedLocation PickUpLocation { get; set; }

        public DefinedLocation DropOffLocation { get; set; }

        public GeoJsonPoint<GeoJson2DGeographicCoordinates> CaptainLocation { get; set; }

        public OrderStatus OrderStatus { get; set; }

        public PaymentMethod? PaymentMethod { get; set; }

        public List<OrderInvoice> Invoices { get; set; }

        public bool ClientDidRate { get; set; }
    }
}
