using HumHum.Backend.DataModels;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Admins.Stores
{
    public class BranchesViewModel
    {
        public Store Store { get; set; }

        public List<BranchViewModel> Branches { get; set; }
    }
}
