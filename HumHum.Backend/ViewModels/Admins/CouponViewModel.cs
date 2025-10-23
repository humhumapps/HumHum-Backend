using HumHum.Backend.DataModels;
using MongoDB.Bson;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Admins
{
    public class CouponViewModel
    {
        public string SerialNumber { get; set; }

        public decimal Amount { get; set; }

        public AmountType AmountType { get; set; }

        public int UsageLimit { get; set; }

        public bool IsCashback { get; set; }

        public bool IsForNewClients { get; set; }

        public List<ObjectId> TargetStores { get; set; }

        public DateTime ExpirationDate { get; set; }
    }
}
