using HumHum.Backend.DataModels;
using HumHum.Backend.ViewModels.Shared.Captains;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.ViewModels.Admins.Reports {
    [BsonIgnoreExtraElements]
    public class CaptainsReportItem {
        public ObjectId Id { get; set; }

        public ObjectId? CompanyId { get; set; }

        public CompanyViewModel Company { get; set; }

        public string Name { get; set; }

        public string MobileNumber { get; set; }

        public decimal Wallet { get; set; }

        public int OrdersCount { get; set; }

        public double Rating { get; set; }

        public bool Availability { get; set; }

        public string IdNumber { get; set; }

        public string VehicleNumber { get; set; }

        public AccountStatus AccountStatus { get; set; }

        public decimal TotalPayments { get; set; }

        public decimal TotalDues { get; set; }

        public decimal NetAmount { get; set; }

        public DateTime RegistrationDate { get; set; }
    }
}
