namespace HumHum.Backend.ViewModels.Admins
{
    public class AdminPermissionViewModel
    {
        public bool IsEnabled { get; set; }

        public bool ReadAccess { get; set; }

        public bool AddAccess { get; set; }

        public bool WriteAccess { get; set; }

        public bool DeleteAccess { get; set; }
    }
}
