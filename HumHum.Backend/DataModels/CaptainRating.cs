using HumHum.Backend.Attributes;
using MongoDB.Bson;

namespace HumHum.Backend.DataModels
{
    [Collection("CaptainsRatings")]
    public class CaptainRating : DatabaseDocument
    {
        public const string OrderIdUniqueIndex = "captain_rating_order_id_unique_index";

        public ObjectId CaptainId { get; set; }

        public ObjectId OrderId { get; set; }

        public ObjectId ClientId { get; set; }

        public int Rating { get; set; }

        public string Comment { get; set; }
    }
}
