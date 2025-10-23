using HumHum.Backend.Attributes;
using MongoDB.Bson;

namespace HumHum.Backend.DataModels
{
    [Collection("StoresRatings")]
    public class StoreRating : DatabaseDocument
    {
        public const string OrderIdUniqueIndex = "store_rating_order_id_unique_index";

        public ObjectId StoreId { get; set; }

        public ObjectId OrderId { get; set; }

        public ObjectId ClientId { get; set; }

        public int Rating { get; set; }

        public string Comment { get; set; }
    }
}
