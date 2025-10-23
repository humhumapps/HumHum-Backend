namespace HumHum.Backend.ViewModels.Shared.Accounts
{
    public class ForgotPasswordEmailViewModel : EmailViewModel
    {
        public string AppName { get; set; }

        public string SubTitle { get; set; }

        public string RecoverPasswordMessage { get; set; }

        public string EmailIgnoreMessage { get; set; }

        public string ResetPassword { get; set; }

        public string CallbackUrl { get; set; }

        public string AppLogoUrl { get; set; }
    }
}
