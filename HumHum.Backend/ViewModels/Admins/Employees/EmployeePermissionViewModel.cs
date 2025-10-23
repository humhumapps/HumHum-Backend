namespace HumHum.Backend.ViewModels.Admins.Employees
{
    public class EmployeePermissionViewModel
    {
        public bool IsEnabled { get; set; }

        public bool ReadAccess { get; set; }

        public bool WriteAccess { get; set; }

        public bool DeleteAccess { get; set; }
    }
}
