using HumHum.Backend.Extensions;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.Attributes
{
    public class StringExactLength : ValidationAttribute, IClientModelValidator
    {
        private readonly bool isRequired;
        private readonly int length;

        public StringExactLength(bool isRequired, int length)
        {
            this.isRequired = isRequired;
            this.length = length;
        }

        protected override ValidationResult IsValid(object value, ValidationContext context)
        {
            var localizer = context.GetRequiredService<IStringLocalizer<SharedResource>>();

            if (value is not string)
                return new ValidationResult(ErrorMessage != null ? localizer[ErrorMessage] : localizer["errorInvalidValue"], new string[] { context.MemberName });

            string stringValue = value as string;

            if (!isRequired && stringValue == null)
            {
                return ValidationResult.Success;
            }

            if (isRequired && string.IsNullOrWhiteSpace(stringValue))
            {
                return new ValidationResult(ErrorMessage != null ? localizer[ErrorMessage] : localizer["errorRequiredField"], new string[] { context.MemberName });
            }

            if (stringValue.Length != length)
            {
                string errorMessage = string.Format(ErrorMessage != null ? localizer[ErrorMessage] : localizer["errorStringLength"], length);

                return new ValidationResult(errorMessage, new string[] { context.MemberName });
            }

            return ValidationResult.Success;
        }

        public void AddValidation(ClientModelValidationContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            var localizer = context.ActionContext.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

            string errorMessage = string.Format(localizer["errorStringLength"], length);

            this.MergeAttribute(context.Attributes, "data-val", "true");
            this.MergeAttribute(context.Attributes, "data-val-string-length", errorMessage);
        }
    }
}
