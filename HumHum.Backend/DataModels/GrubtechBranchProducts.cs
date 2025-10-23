using HumHum.Backend.Attributes;
using MongoDB.Bson;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("GrubtechBranchesProducts")]
    public class GrubtechBranchProducts : DatabaseDocument
    {
        public ObjectId BranchId { get; set; }

        public string GrubtechBranchId { get; set; }

        public string MenuId { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public string ArabicDescription { get; set; }

        public string EnglishDescription { get; set; }

        public string ImageUrl { get; set; }

        public string CurrencyCode { get; set; }

        public List<GrubtechBranchProductCategory> Categories { get; set; }

        public List<string> Tags { get; set; }
    }
}
