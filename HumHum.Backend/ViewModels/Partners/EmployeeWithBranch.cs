using HumHum.Backend.DataModels;

namespace HumHum.Backend.ViewModels.Partners
{
    public class EmployeeWithBranch : Employee
    {
        public Branch Branch { get; set; }
    }
}
