using HumHum.Backend.ViewModels.Shared.Stores;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Employees.Stores
{
    [BsonIgnoreExtraElements]
    public class StoreBranchesViewModel
    {
        public ObjectId Id { get; set; }

        public List<string> MenuImages { get; set; }

        public List<BranchWithEmployee> Branches { get; set; }
    }
}
