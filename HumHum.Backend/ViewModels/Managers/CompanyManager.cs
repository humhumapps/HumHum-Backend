using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using Newtonsoft.Json;

namespace HumHum.Backend.ViewModels.Managers
{
    [BsonIgnoreExtraElements]
    public class CompanyManager
    {
        public ObjectId Id { get; set; }

        public string Name { get; set; }

        public CompanyAccountType AccountType { get; set; }

        public string ManagerName { get; set; }

        public string ManagerMobileNumber { get; set; }

        public string ManagerEmail { get; set; }

        [JsonIgnore]
        public string ManagerPassword { get; set; }
    }
}
