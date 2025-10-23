using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.ViewModels.Admins.Captains
{
    [BsonIgnoreExtraElements]
    public class CaptainExportItem
    {
        //public ObjectId Id { get; set; }

        public string Name { get; set; }

        public string MobileNumber { get; set; }

        public string Email { get; set; }

        public decimal Wallet { get; set; }

        public int OrdersCount { get; set; }

        public double Rating { get; set; }

        public bool Availability { get; set; }

        public string ProfilePhoto { get; set; }

        public string IdNumber { get; set; }

        public string VehicleNumber { get; set; }

        public DateTime RegistrationDate { get; set; }
    }
}
