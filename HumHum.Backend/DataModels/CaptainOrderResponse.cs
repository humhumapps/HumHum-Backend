using MongoDB.Bson;
using System;

namespace HumHum.Backend.DataModels
{
    public class CaptainOrderResponse : DatabaseDocument
    {
        public ObjectId CaptainId { get; set; }

        public CaptainOrderAction CaptainAction { get; set; }

        public DateTime ResponseTime { get; set; }
    }
}
