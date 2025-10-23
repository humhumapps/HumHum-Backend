namespace HumHum.Backend.ViewModels.Shared.Accounts
{
    public class AccountVerificationEmailViewModel : EmailViewModel
    {
        public string AppName { get; set; }

        public string Subtitle { get; set; }

        public string EmailIgnoreMessage { get; set; }

        public string AppLogoUrl { get; set; }
    }
}
