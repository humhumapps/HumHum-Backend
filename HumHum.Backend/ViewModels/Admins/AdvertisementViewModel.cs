using HumHum.Backend.DataModels;
using HumHum.Backend.ViewModels.Admins.Stores;
using MongoDB.Bson;

namespace HumHum.Backend.ViewModels.Admins
{
    public class AdvertisementViewModel
    {
        public ObjectId Id { get; set; }

        public int Position { get; set; }

        public AdvertisementType AdvertisementType { get; set; }

        public string Link { get; set; }

        public ObjectId? StoreId { get; set; }

        public StoreDataViewModel Store { get; set; }

        public string Image { get; set; }
    }
}
