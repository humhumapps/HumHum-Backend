using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.DataModels
{
    [Collection("CompaniesDues")]
    public class CompanyDue : DatabaseDocument
    {
        public const string SerialNumberUniqueIndex = "company_due_serial_number_unique_index";

        public ObjectId CompanyId { get; set; }

        public ObjectId? OrderId { get; set; }

        public string SerialNumber { get; set; }

        public decimal Amount { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime TimeAdded { get; set; }

        public CompanyDueType DueType { get; set; }

        public string OtherDueType { get; set; }

        public string Note { get; set; }

        public static string GetDueTypeDescription(int dueType, string otherDueType)
        {
            string description;

            switch ((CompanyDueType)dueType)
            {
                case CompanyDueType.PaidDues:
                    description = "paidDues";
                    break;
                case CompanyDueType.Other:
                    description = otherDueType;
                    break;
                default:
                    description = "-";
                    break;
            }

            return description;
        }
    }
}
