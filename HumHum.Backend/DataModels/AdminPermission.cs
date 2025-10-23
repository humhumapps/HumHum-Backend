namespace HumHum.Backend.DataModels
{
    public class AdminPermission : DatabaseDocument
    {
        public string Code { get; set; }

        public bool IsEnabled { get; set; }

        public bool ReadAccess { get; set; }

        public bool AddAccess { get; set; }

        public bool WriteAccess { get; set; }

        public bool DeleteAccess { get; set; }
    }
}
