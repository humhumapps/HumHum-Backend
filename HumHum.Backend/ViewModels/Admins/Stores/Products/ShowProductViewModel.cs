using HumHum.Backend.DataModels;
using MongoDB.Bson;
using System;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Stores.Products
{
    public class ShowProductViewModel
    {
        public ObjectId Id { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public string ArabicDescription { get; set; }

        public string EnglishDescription { get; set; }

        public decimal Price { get; set; }

        public AmountType DiscountAmountType { get; set; }

        public decimal DiscountAmount { get; set; }

        public bool IsAvailable { get; set; }

        public string Image { get; set; }

        public StoreWorkSchedule WorkSchedule { get; set; }

        public ScheduleType? ScheduleType { get; set; }

        [DataType(DataType.Time)]
        public DateTime? FirstShiftStart { get; set; }

        [DataType(DataType.Time)]
        public DateTime? FirstShiftEnd { get; set; }

        [DataType(DataType.Time)]
        public DateTime? SecondShiftStart { get; set; }

        [DataType(DataType.Time)]
        public DateTime? SecondShiftEnd { get; set; }
    }
}
