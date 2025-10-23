using MongoDB.Bson;

namespace HumHum.Backend.ApiModels.Grubtech.Orders
{
    public class GrubtechClientModel
    {
        public ObjectId Id { get; set; }

        public string Name { get; set; }

        public string MobileNumber { get; set; }
    }
}
