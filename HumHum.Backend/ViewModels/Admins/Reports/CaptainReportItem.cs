using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.ViewModels.Admins.Reports
{
    [BsonIgnoreExtraElements]
    public class CaptainReportItem
    {
        public ObjectId Id { get; set; }

        public DateTime Date { get; set; }

        public decimal Amount { get; set; } 

        public string SerialNumber { get; set; }

        public int TransactionType { get; set; }

        public int Type { get; set; }

        public string OtherType { get; set; }

        public string Note { get; set; }
    }
}
