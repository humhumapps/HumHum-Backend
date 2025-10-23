namespace HumHum.Backend.Models
{
    public class StorageConfiguration
    {
        public string ServiceEndPoint { get; set; }

        public string FormattedFileUrl { get; set; }

        public string AccountKey { get; set; }

        public string AccountSecret { get; set; }

        public string AdminsContainer { get; set; }

        public string EmployeesContainer { get; set; }

        public string CaptainsContainer { get; set; }

        public string CaptainsDocumentsContainer { get; set; }

        public string ClientsContainer { get; set; }

        public string StoresContainer { get; set; }

        public string ProductsContainer { get; set; }

        public string MenusContainer { get; set; }

        public string AdvertisementsContainer { get; set; }

        public string OrdersContainer { get; set; }

        public string SupportChatContainer { get; set; }

        public string StaticFilesContainer { get; set; }
    }
}
