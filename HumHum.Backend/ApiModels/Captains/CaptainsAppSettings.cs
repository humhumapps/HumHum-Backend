using System;

namespace HumHum.Backend.ApiModels.Captains
{
    public class CaptainsAppSettings
    {
        public int AndroidAppVersion { get; set; }

        public DateTime? AndroidAppDate { get; set; }

        public int iOSAppVersion { get; set; }

        public DateTime? iOSAppDate { get; set; }

        public string ArabicTermsAndConditions { get; set; }

        public string ArabicPrivacyPolicy { get; set; }

        public string EnglishTermsAndConditions { get; set; }

        public string EnglishPrivacyPolicy { get; set; }

        public string OutdatedAppArabicMessage { get; set; }

        public string OutdatedAppEnglishMessage { get; set; }

        public string IOSAppUrl { get; set; }

        public int CaptainLocationUpdateInterval { get; set; }

        public int SmsVerificationResendTime { get; set; }
    }
}
