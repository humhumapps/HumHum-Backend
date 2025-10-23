using HumHum.Backend.Attributes;
using MongoDB.Bson;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("Stores")]
    public class Store : DatabaseDocument
    {
        public List<ObjectId> Categories { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public decimal? MinimumOrderAmount { get; set; }

        public AmountType? CommissionType { get; set; }

        public decimal? CommissionAmount { get; set; }

        public decimal Wallet { get; set; }

        public double Rating { get; set; }

        public string Image { get; set; }

        public List<string> MenuImages { get; set; }

        public bool IsActive { get; set; }

        public bool IsCashOnly { get; set; }

        public int? TopListPosition { get; set; }

        public string Email { get; set; }
    }
}
