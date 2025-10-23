using HumHum.Backend.DataModels;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.ViewModels.Shared.Orders
{
    [BsonIgnoreExtraElements]
    public record OrderStatistics(decimal TotalPrice, LatLng PickUpLocation, LatLng DropOffLocation, DateTime StartTime, DateTime? ConfirmationTime, OrderStatus OrderStatus);
}
