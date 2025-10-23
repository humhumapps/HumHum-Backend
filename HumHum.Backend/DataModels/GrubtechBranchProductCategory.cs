using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    public class GrubtechBranchProductCategory : DatabaseDocument
    {
        public string CategoryId { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public string ArabicDescription { get; set; }

        public string EnglishDescription { get; set; }

        public WorkSchedule WorkSchedule { get; set; }

        public List<GrubtechBranchProduct> Products { get; set; }

        public int Position { get; set; }
    }
}
