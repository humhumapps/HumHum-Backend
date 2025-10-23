namespace HumHum.Backend.ViewModels.Admins.TechnicalSupport
{
    public class TechnicalSupportStatisticsViewModel
    {
        public long? ClientsUnrepliedCount { get; set; }

        public long? CaptainsUnrepliedCount { get; set; }

        public long? EmployeesUnrepliedCount { get; set; }

        public long TotalCount => (ClientsUnrepliedCount ?? 0) + (CaptainsUnrepliedCount ?? 0) + (EmployeesUnrepliedCount ?? 0);
    }
}
