using MongoDB.Bson;
using Newtonsoft.Json;

namespace HumHum.Backend.DataModels
{
    public class VehicleBrandData
    {
        public ObjectId? BrandId { get; set; }

        public string BrandName { get; set; }

        public ObjectId? ModelId { get; set; }

        public string ModelName { get; set; }
    }
}
