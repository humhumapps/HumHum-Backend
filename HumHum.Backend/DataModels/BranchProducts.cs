using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    public class BranchProducts : DatabaseDocument
    {
        public List<BranchProduct> Products { get; set; }

        public bool IsAvailable { get; set; }
    }
}
