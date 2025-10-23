using HumHum.Backend.Extensions;
using HumHum.Backend.Misc;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using PhoneNumbers;
using System;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace HumHum.Backend.Attributes
{
    public class InternationalMobileNumber : ValidationAttribute, IClientModelValidator
    {
        private readonly bool isRequired;
        private readonly string countryCode;

        public InternationalMobileNumber(bool isRequired, string countryCode)
        {
            this.isRequired = isRequired;
            this.countryCode = countryCode;
        }

        protected override ValidationResult IsValid(object oValue, ValidationContext context)
        {
            var localizer = context.GetRequiredService<IStringLocalizer<SharedResource>>();

            if (oValue is string == false && oValue != null)
                return new ValidationResult(errorMessage: ErrorMessage != null ? localizer[ErrorMessage] : localizer["errorInvalidValue"],
                    new string[] { context.MemberName });

            string value = (string)oValue;
            if (isRequired && string.IsNullOrEmpty(value: value))
                return new ValidationResult(errorMessage: ErrorMessage != null ? localizer[ErrorMessage] : localizer["errorRequiredField"],
                    new string[] { context.MemberName });

            if (!isRequired && string.IsNullOrEmpty(value: value))
                return ValidationResult.Success;

            bool result;

            if (string.IsNullOrWhiteSpace(countryCode))
            {
                result = Regex.IsMatch(value, Const.Formats.InternationalPhoneNumberPattern);
            }
            else
            {
                try
                {
                    PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

                    result = phoneNumberUtil.IsValidNumberForRegion(phoneNumberUtil.Parse(value, countryCode), countryCode);
                }
                catch
                {
                    result = false;
                }
            }

            return result ? ValidationResult.Success :
                new ValidationResult(errorMessage: ErrorMessage != null ? localizer[ErrorMessage] : localizer["errorInvalidMobileNumber"],
                new string[] { context.MemberName });
        }

        public void AddValidation(ClientModelValidationContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            var localizer = context.ActionContext.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

            this.MergeAttribute(context.Attributes, "data-val", "true");
            this.MergeAttribute(context.Attributes, "data-val-international-mobile-number", localizer["errorInvalidMobileNumber"]);
        }
    }
}
