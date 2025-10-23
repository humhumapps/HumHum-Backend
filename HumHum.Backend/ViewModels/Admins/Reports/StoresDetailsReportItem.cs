using HumHum.Backend.DataModels;
using HumHum.Backend.ViewModels.Admins.Stores;
using HumHum.Backend.ViewModels.Shared.Stores;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Admins.Reports
{
    [BsonIgnoreExtraElements]
    public class StoresDetailsReportItem
    {
        public ObjectId Id { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public decimal? MinimumOrderAmount { get; set; }

        public AmountType? CommissionType { get; set; }

        public decimal? CommissionAmount { get; set; }

        public decimal Wallet { get; set; }

        public double Rating { get; set; }

        public List<BranchWithEmployee> Branches { get; set; }

        public OrderWithStatusViewModel[] Orders { get; set; }

        public int OrdersCount { get; set; }

        public int UnconfirmedOrdersCount { get; set; }

        public bool IsActive { get; set; }

        public bool IsCashOnly { get; set; }

        public string Email { get; set; }
    }
}
