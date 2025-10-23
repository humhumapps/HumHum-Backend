using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("EmployeesSupportChats")]
    public class EmployeeSupportChat : DatabaseDocument
    {
        public const string EmployeeIdUniqueIndex = "employee_support_chat_employee_id_unique_index";

        public ObjectId EmployeeId { get; set; }

        public List<EmployeeSupportChatMessage> Messages { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime CreatedAt { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime UpdatedAt { get; set; }
    }
}
