using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Shared.Stores
{
    [BsonIgnoreExtraElements]
    public class StoreViewModel
    {
        public ObjectId Id { get; set; }

        public List<StoreCategory> StoresCategories { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public decimal? MinimumOrderAmount { get; set; }

        public AmountType? CommissionType { get; set; }

        public decimal? CommissionAmount { get; set; }

        public decimal Wallet { get; set; }

        public double Rating { get; set; }

        public string Image { get; set; }

        public List<string> MenuImages { get; set; }

        public List<BranchWithEmployee> Branches { get; set; }

        public bool IsActive { get; set; }

        public bool IsCashOnly { get; set; }

        public bool AddToTopList => TopListPosition != null;

        public int? TopListPosition { get; set; }

        public string Email { get; set; }
    }
}
