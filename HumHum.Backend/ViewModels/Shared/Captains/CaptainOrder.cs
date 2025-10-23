using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Shared.Captains
{
    [BsonIgnoreExtraElements]
    public class CaptainOrder
    {
        public ObjectId Id { get; set; }

        public DefinedLocation PickUpLocation { get; set; }

        public DefinedLocation DropOffLocation { get; set; }

        public OrderStatus OrderStatus { get; set; }
    }
}
