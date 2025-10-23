using HumHum.Backend.Attributes;
using MongoDB.Bson;

namespace HumHum.Backend.DataModels
{
    [Collection("Advertisements")]
    public class Advertisement : DatabaseDocument
    {
        public int Position { get; set; }

        public AdvertisementType AdvertisementType { get; set; }

        public string Link { get; set; }

        public ObjectId? StoreId { get; set; }

        public string Image { get; set; }
    }
}
