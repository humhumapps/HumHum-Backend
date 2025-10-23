using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("Coupons")]
    public class Coupon : DatabaseDocument
    {
        public const string SerialNumberUniqueIndex = "coupon_serial_number_unique_index";

        public string SerialNumber { get; set; }

        public DiscountTargetType DiscountType { get; set; }

        public decimal Amount { get; set; }

        public DiscountAmountType AmountType { get; set; }

        public int? UsageLimit { get; set; }

        public int? RemainingUsage { get; set; }

        public decimal? PurchaseAmount { get; set; }

        public bool IsCashback { get; set; }

        public bool IsForNewClients { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? BeginningDate { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? ExpirationDate { get; set; }

        public List<ObjectId> TargetStores { get; set; }

        public List<string> UnregisteredClients { get; set; }

        public List<ObjectId> Clients { get; set; }

        public bool IsActive { get; set; }
    }
}
