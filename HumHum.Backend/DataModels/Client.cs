using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("Clients")]
    public class Client : DatabaseDocument
    {
        public const string MobileNumberUniqueIndex = "client_mobile_number_unique_index";
        public const string EmailUniqueIndex = "client_email_unique_index";

        public int? EssalyCustomerId { get; set; }

        [JsonIgnore]
        public string Password { get; set; }

        public string Name { get; set; }

        public Gender Gender { get; set; }

        public string MobileNumber { get; set; }

        public string Email { get; set; }

        public List<SavedAddress> SavedAddresses { get; set; }

        public decimal Wallet { get; set; }

        public int OrdersCount { get; set; }

        public double Rating { get; set; }

        public string ProfilePhoto { get; set; }

        [JsonIgnore]
        public bool VerifiedMobileNumber { get; set; }

        [JsonIgnore]
        public AccountStatus AccountStatus { get; set; }

        [JsonIgnore]
        public DeviceType DeviceType { get; set; }

        public ObjectId? Uid { get; set; }

        [JsonIgnore]
        public string Token { get; set; }

        [JsonIgnore]
        public string Language { get; set; }

        public bool EnableNotifications { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime RegistrationDate { get; set; }
    }
}
