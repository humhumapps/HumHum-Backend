using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    public class GrubtechBranchProduct : DatabaseDocument
    {
        public string ItemId { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public string ArabicDescription { get; set; }

        public string EnglishDescription { get; set; }

        public string ImageUrl { get; set; }

        public decimal Price { get; set; }

        public List<GrubtechBranchProductAddon> Addons { get; set; }

        public int? MaxPermitted { get; set; }

        public int? MinPermitted { get; set; }

        public List<string> Tags { get; set; }

        public bool IsAvailable { get; set; }

        public int Position { get; set; }
    }
}
