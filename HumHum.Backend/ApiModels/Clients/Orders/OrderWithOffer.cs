using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    [BsonIgnoreExtraElements]
    public class OrderWithOffer
    {
        public ObjectId Id { get; set; }

        public OfferIdViewModel Offer { get; set; }
    }

    [BsonIgnoreExtraElements]
    public record OfferIdViewModel(ObjectId OfferId);
}
