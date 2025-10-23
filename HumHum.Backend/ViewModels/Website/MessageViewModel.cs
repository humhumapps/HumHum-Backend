namespace HumHum.Backend.ViewModels.Website
{
    public class MessageViewModel
    {
        public bool Result { get; set; }

        public string Message { get; set; }

        public string TargetArea { get; set; }

        public string TargetPage { get; set; }

        public string area { get; set; } = "Website";
    }
}
