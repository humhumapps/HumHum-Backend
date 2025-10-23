using HumHum.Backend.DataModels;
using HumHum.Backend.ViewModels.Shared.Orders;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Admins.Clients
{
    [BsonIgnoreExtraElements]
    public class ClientViewModel
    {
        public ObjectId Id { get; set; }

        public string Name { get; set; }

        public Gender Gender { get; set; }

        public string MobileNumber { get; set; }

        public string Email { get; set; }

        public List<SavedAddress> SavedAddresses { get; set; }

        public decimal Wallet { get; set; }

        public int OrdersCount { get; set; }

        public double Rating { get; set; }

        public string ProfilePhoto { get; set; }

        public bool VerifiedMobileNumber { get; set; }

        public AccountStatus AccountStatus { get; set; }

        public DeviceType DeviceType { get; set; }

        public List<OrderInfoViewModel> Orders { get; set; }

        public List<ClientSupportTicketInfoViewModel> SupportTickets { get; set; }

        public DateTime RegistrationDate { get; set; }
    }
}
