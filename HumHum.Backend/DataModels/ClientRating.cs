using HumHum.Backend.Attributes;
using MongoDB.Bson;

namespace HumHum.Backend.DataModels
{
    [Collection("ClientsRatings")]
    public class ClientRating : DatabaseDocument
    {
        public const string OrderIdUniqueIndex = "client_rating_order_id_unique_index";

        public ObjectId ClientId { get; set; }

        public ObjectId OrderId { get; set; }

        public ObjectId CaptainId { get; set; }

        public int Rating { get; set; }

        public string Comment { get; set; }
    }
}
