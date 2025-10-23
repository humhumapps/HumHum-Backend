using HumHum.Backend.DataModels;
using MongoDB.Bson;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Grubtech.Orders
{
    public class GrubtechOrderWithClientModel
    {
        public ObjectId Id { get; set; }

        public GrubtechClientModel Client { get; set; }

        public ObjectId? StoreId { get; set; }

        public string SerialNumber { get; set; }

        public List<CartProduct> Cart { get; set; }

        public string Note { get; set; }

        public decimal ProductsPrice { get; set; }

        public decimal DeliveryPrice { get; set; }

        public CouponUsage Coupon { get; set; }

        public OfferUsage Offer { get; set; }

        public decimal? Wallet { get; set; }

        public decimal NetAmount { get; set; }

        public DefinedLocation DropOffLocation { get; set; }

        public DateTime? ConfirmationTime { get; set; }

        public PaymentMethod? PaymentMethod { get; set; }

        public BranchOrderStatus BranchOrderStatus { get; set; }
    }
}
