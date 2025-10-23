using HumHum.Backend.DataModels;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.ViewModels.Admins.Clients
{
    [BsonIgnoreExtraElements]
    public class ClientExportItem
    {
        //public ObjectId Id { get; set; }

        public string Name { get; set; }

        public Gender Gender { get; set; }

        public string MobileNumber { get; set; }

        public string Email { get; set; }

        public decimal Wallet { get; set; }

        public int OrdersCount { get; set; }

        public double Rating { get; set; }

        public string ProfilePhoto { get; set; }

        public DateTime RegistrationDate { get; set; }
    }
}
