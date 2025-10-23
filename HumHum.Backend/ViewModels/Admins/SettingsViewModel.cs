using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins
{
    public class SettingsViewModel : IValidatableObject
    {
        public bool AutomaticCaptainsApproval { get; set; }

        public bool AutomaticCaptainsPayouts { get; set; }

        public bool ActivateFreeCaptainsDay { get; set; }

        public DayOfWeek? CaptainsFreeDayOfWeek { get; set; }

        public bool ActivateAutomaticCaptainsAccountsClosing { get; set; }

        public DayOfWeek? CaptainsAccountsClosingDayOfWeek { get; set; }

        public DateTime? CaptainsAccountsClosingTime { get; set; }

        public decimal CaptainFeesLimit { get; set; }

        public AmountType CaptainPerOrderCommissionType { get; set; }

        public decimal CaptainPerOrderCommission { get; set; }

        public AmountType StorePerOrderCommissionType { get; set; }

        public decimal StorePerOrderCommission { get; set; }

        public AmountType ServiceFeesType { get; set; }

        public decimal ServiceFees { get; set; }

        public decimal VatPercentage { get; set; }

        public int CaptainsDispatchingDistance { get; set; }

        public int CaptainsDispatchingDistanceIncrease { get; set; }

        public int DispatchingRetries { get; set; }

        public int CaptainsResponseTimeout { get; set; }

        public int CaptainLocationUpdateInterval { get; set; }

        public int CaptainLastLocationUpdateLimit { get; set; }

        public int OrderRetriesTimeInterval { get; set; }

        public int OrderDispatchingTimeout { get; set; }

        public decimal DeliveryInitialPrice { get; set; }

        public int DeliveryInitialDistance { get; set; }

        public decimal DeliveryPricePerKilometer { get; set; }

        public int StoresSearchDistance { get; set; }

        public int NearbyPickUpSearchDistance { get; set; }

        public int NearbyDropOffSearchDistance { get; set; }

        public bool ActivateFastShippingService { get; set; }

        public bool AllowMultipleDiscounts { get; set; }

        public bool AllowSendingOrdersDataToTGA { get; set; }

        public bool AllowSendingOrdersToCITC { get; set; }

        public int ClientOngoingOrdersLimit { get; set; }

        public int AndroidClientAppVersion { get; set; } = 0;

        public DateTime? AndroidClientAppDate { get; set; }

        public int iOSClientAppVersion { get; set; } = 0;

        public DateTime? iOSClientAppDate { get; set; }

        public int AndroidCaptainAppVersion { get; set; } = 0;

        public DateTime? AndroidCaptainAppDate { get; set; }

        public int iOSCaptainAppVersion { get; set; } = 0;

        public DateTime? iOSCaptainAppDate { get; set; }

        public int AndroidEmployeeAppVersion { get; set; } = 0;

        public DateTime? AndroidEmployeeAppDate { get; set; }

        public int iOSEmployeeAppVersion { get; set; } = 0;

        public DateTime? iOSEmployeeAppDate { get; set; }

        public int AddressPickerTimeLimit { get; set; } = 60;

        public int SmsVerificationBlockPeriod { get; set; } = 6;

        public int MaximumVerificationRetries { get; set; } = 10;

        public int SmsVerificationResendTime { get; set; } = 120;

        public bool ActivateComingSoonMode { get; set; }

        public string ComingSoonArabicTitle { get; set; }

        public string ComingSoonEnglishTitle { get; set; }

        public string ComingSoonArabicMessage { get; set; }

        public string ComingSoonEnglishMessage { get; set; }

        public DateTime? ComingSoonModeDate { get; set; }

        public string ComingSoonImage { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicTermsAndConditions { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicPrivacyPolicy { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishTermsAndConditions { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishPrivacyPolicy { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string AdminPassword { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

            if (ActivateComingSoonMode && string.IsNullOrEmpty(ComingSoonArabicTitle))
            {
                yield return new ValidationResult(localizer["errorRequiredField"], new string[] { nameof(ComingSoonArabicTitle) });
            }

            if (ActivateComingSoonMode && string.IsNullOrEmpty(ComingSoonEnglishTitle))
            {
                yield return new ValidationResult(localizer["errorRequiredField"], new string[] { nameof(ComingSoonEnglishTitle) });
            }

            if (ActivateFreeCaptainsDay && CaptainsFreeDayOfWeek == null)
            {
                yield return new ValidationResult(localizer["errorFreeCaptainsDay"]);
            }
            else if (ActivateAutomaticCaptainsAccountsClosing && CaptainsAccountsClosingTime == null)
            {
                yield return new ValidationResult(localizer["errorCaptainsAccountsClosingDay"]);
            }
            else if (AndroidClientAppVersion > 0 && AndroidClientAppDate == null)
            {
                yield return new ValidationResult(localizer["errorAndroidClientApp"]);
            }
            else if (AndroidCaptainAppVersion > 0 && AndroidCaptainAppDate == null)
            {
                yield return new ValidationResult(localizer["errorAndroidCaptainApp"]);
            }
            else if (iOSClientAppVersion > 0 && iOSClientAppDate == null)
            {
                yield return new ValidationResult(localizer["erroriOSClientApp"]);
            }
            else if (iOSCaptainAppVersion > 0 && iOSCaptainAppDate == null)
            {
                yield return new ValidationResult(localizer["erroriOSCaptainApp"]);
            }
        }

        public static StackExchange.Redis.RedisKey[] GetAllKeys()
        {
            return new StackExchange.Redis.RedisKey[]
            {
                nameof(AutomaticCaptainsApproval),
                nameof(AutomaticCaptainsPayouts),
                nameof(ActivateFreeCaptainsDay),
                nameof(CaptainsFreeDayOfWeek),
                nameof(ActivateAutomaticCaptainsAccountsClosing),
                nameof(CaptainsAccountsClosingDayOfWeek),
                nameof(CaptainsAccountsClosingTime),
                nameof(CaptainFeesLimit),
                nameof(CaptainPerOrderCommissionType),
                nameof(CaptainPerOrderCommission),
                nameof(StorePerOrderCommissionType),
                nameof(StorePerOrderCommission),
                nameof(ServiceFeesType),
                nameof(ServiceFees),
                nameof(VatPercentage),
                nameof(CaptainsDispatchingDistance),
                nameof(CaptainsDispatchingDistanceIncrease),
                nameof(DispatchingRetries),
                nameof(CaptainsResponseTimeout),
                nameof(CaptainLocationUpdateInterval),
                nameof(CaptainLastLocationUpdateLimit),
                nameof(OrderRetriesTimeInterval),
                nameof(OrderDispatchingTimeout),
                nameof(DeliveryInitialPrice),
                nameof(DeliveryInitialDistance),
                nameof(DeliveryPricePerKilometer),
                nameof(StoresSearchDistance),
                nameof(NearbyPickUpSearchDistance),
                nameof(NearbyDropOffSearchDistance),
                nameof(ActivateFastShippingService),
                nameof(AllowMultipleDiscounts),
                nameof(AllowSendingOrdersDataToTGA),
                nameof(AllowSendingOrdersToCITC),
                nameof(ClientOngoingOrdersLimit),
                nameof(AndroidClientAppVersion),
                nameof(AndroidClientAppDate),
                nameof(iOSClientAppVersion),
                nameof(iOSClientAppDate),
                nameof(AndroidCaptainAppVersion),
                nameof(AndroidCaptainAppDate),
                nameof(iOSCaptainAppVersion),
                nameof(iOSCaptainAppDate),
                nameof(AndroidEmployeeAppVersion),
                nameof(AndroidEmployeeAppDate),
                nameof(iOSEmployeeAppVersion),
                nameof(iOSEmployeeAppDate),
                nameof(AddressPickerTimeLimit),
                nameof(SmsVerificationBlockPeriod),
                nameof(MaximumVerificationRetries),
                nameof(SmsVerificationResendTime),
                nameof(ActivateComingSoonMode),
                nameof(ComingSoonArabicTitle),
                nameof(ComingSoonEnglishTitle),
                nameof(ComingSoonArabicMessage),
                nameof(ComingSoonEnglishMessage),
                nameof(ComingSoonModeDate),
                nameof(ComingSoonImage),
                nameof(ArabicTermsAndConditions),
                nameof(ArabicPrivacyPolicy),
                nameof(EnglishTermsAndConditions),
                nameof(EnglishPrivacyPolicy)
            };
        }
    }
}
