using MongoDB.Bson;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Clients
{
    public class FetchStoresModel
    {
        [Range(-90d, 90d)]
        public double Latitude { get; set; }

        [Range(-180d, 180d)]
        public double Longitude { get; set; }

        public string CategoryId { get; set; }

        public ObjectId? ClientId { get; set; }

        public string Search { get; set; }

        public int? Page { get; set; }
    }
}
