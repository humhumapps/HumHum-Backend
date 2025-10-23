using HumHum.Backend.Extensions;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.Attributes
{
    public class Words : ValidationAttribute, IClientModelValidator
    {
        private readonly bool isRequired;
        private readonly int minWords;

        public Words(bool isRequired, int minWords)
        {
            this.isRequired = isRequired;
            this.minWords = minWords;
        }

        protected override ValidationResult IsValid(object oValue, ValidationContext context)
        {
            var localizer = context.GetRequiredService<IStringLocalizer<SharedResource>>();

            if (oValue is string == false && oValue != null)
                return new ValidationResult(ErrorMessage != null ? localizer[ErrorMessage] : localizer["errorInvalidValue"], new string[] { context.MemberName });

            string value = oValue as string;

            if (isRequired && string.IsNullOrWhiteSpace(value))
                return new ValidationResult(ErrorMessage != null ? localizer[ErrorMessage] : localizer["errorRequiredField"], new string[] { context.MemberName });

            char[] delimiters = new char[] { ' ', '\r', '\n' };

            int numberOfWords = value.Split(separator: delimiters, options: StringSplitOptions.RemoveEmptyEntries).Length;

            return numberOfWords >= minWords ? ValidationResult.Success :
                new ValidationResult(ErrorMessage != null ? localizer[ErrorMessage] : string.Format(localizer["errorMinimumWords"], minWords), new string[] { context.MemberName });
        }

        public void AddValidation(ClientModelValidationContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            var localizer = context.ActionContext.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

            this.MergeAttribute(context.Attributes, "data-val", "true");
            this.MergeAttribute(context.Attributes, "data-val-words", string.Format(localizer["errorMinimumWords"], minWords));
        }
    }
}
