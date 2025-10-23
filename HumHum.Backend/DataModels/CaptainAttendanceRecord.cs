using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.DataModels
{
    [Collection("CaptainsAttendanceRecords")]
    public class CaptainAttendanceRecord : DatabaseDocument
    {
        public ObjectId CaptainId { get; set; }

        public CaptainAttendanceEvent AttendanceEvent { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime EventTime { get; set; }
    }
}
