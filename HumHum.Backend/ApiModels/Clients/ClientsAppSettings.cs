using System;

namespace HumHum.Backend.ApiModels.Clients
{
    public class ClientsAppSettings
    {
        public int AndroidAppVersion { get; set; }

        public DateTime? AndroidAppDate { get; set; }

        public int iOSAppVersion { get; set; }

        public DateTime? iOSAppDate { get; set; }

        public int AddressPickerTimeLimit { get; set; }

        public string ArabicTermsAndConditions { get; set; }

        public string ArabicPrivacyPolicy { get; set; }

        public string EnglishTermsAndConditions { get; set; }

        public string EnglishPrivacyPolicy { get; set; }

        public string OutdatedAppArabicMessage { get; set; }

        public string OutdatedAppEnglishMessage { get; set; }

        public string IOSAppUrl { get; set; }

        public bool ActivateFastShippingService { get; set; }

        public bool AllowMultipleDiscounts { get; set; }

        public int SmsVerificationResendTime { get; set; }

        public bool ActivateComingSoonMode { get; set; }

        public string ComingSoonArabicTitle { get; set; }

        public string ComingSoonEnglishTitle { get; set; }

        public string ComingSoonArabicMessage { get; set; }

        public string ComingSoonEnglishMessage { get; set; }

        public DateTime? ComingSoonModeDate { get; set; }

        public string ComingSoonImage { get; set; }
    }
}
