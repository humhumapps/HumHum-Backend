using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Employees
{
	[BsonIgnoreExtraElements]
    public class EmployeeOrderDetails
    {
        public ObjectId Id { get; set; }

        public ObjectId? EmployeeId { get; set; }

        public UserDetails Captain { get; set; }

        public string SerialNumber { get; set; }

        public string Products { get; set; }

        public List<CartProduct> Cart { get; set; }

        public decimal ProductsPrice { get; set; }

        public DefinedLocation PickUpLocation { get; set; }

        public DateTime? ConfirmationTime { get; set; }

        public OrderStatus OrderStatus { get; set; }
    }
}
