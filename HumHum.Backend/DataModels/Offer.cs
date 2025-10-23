using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("Offers")]
    public class Offer : DatabaseDocument
    {
        public string ArabicTitle { get; set; }

        public string EnglishTitle { get; set; }

        public string ArabicDescription { get; set; }

        public string EnglishDescription { get; set; }

        public DiscountTargetType DiscountType { get; set; }

        public decimal Amount { get; set; }

        public DiscountAmountType AmountType { get; set; }

        public int? UsageLimit { get; set; }

        public int? RemainingUsage { get; set; }

        public decimal? PurchaseAmount { get; set; }

        public DateTime? OfferStartTime { get; set; }

        public DateTime? OfferEndTime { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? BeginningDate { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? ExpirationDate { get; set; }

        public List<ObjectId> TargetStores { get; set; }

        public List<ObjectId> TargetClients { get; set; }

        public int? ClientDailyLimit { get; set; }

        public bool IsActive { get; set; }

        public int Position { get; set; }
    }
}
