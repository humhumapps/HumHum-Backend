namespace HumHum.Backend.DataModels
{
    public class EmployeePermission : DatabaseDocument
    {
        public string Code { get; set; }

        public bool IsEnabled { get; set; }

        public bool ReadAccess { get; set; }

        public bool WriteAccess { get; set; }

        public bool DeleteAccess { get; set; }
    }
}
