using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.Attributes
{
    public class DatabaseObjectId : ValidationAttribute
    {
        private readonly bool isRequired;

        public DatabaseObjectId(bool isRequired)
        {
            this.isRequired = isRequired;
        }

        protected override ValidationResult IsValid(object oValue, ValidationContext context)
        {
            var localizer = context.GetRequiredService<IStringLocalizer<SharedResource>>();

            if (oValue is string == false && oValue != null)
                return new ValidationResult(errorMessage: localizer["errorInvalidValue"], new string[] { context.MemberName });

            string value = oValue as string;

            if (isRequired && string.IsNullOrWhiteSpace(value))
                return new ValidationResult(errorMessage: localizer["errorRequiredField"], new string[] { context.MemberName });

            if (!isRequired && string.IsNullOrWhiteSpace(value))
                return ValidationResult.Success;

            if (!ObjectId.TryParse(value, out var _))
                return new ValidationResult(errorMessage: localizer["errorInvalidDatabaseId"], new string[] { context.MemberName });

            return ValidationResult.Success;
        }

        public void AddValidation(ClientModelValidationContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            var localizer = context.ActionContext.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

            MergeAttribute(context.Attributes, "data-val", "true");
            MergeAttribute(context.Attributes, "data-val-database-id", localizer["errorInvalidDatabaseId"]);
        }

        private bool MergeAttribute(IDictionary<string, string> attributes, string key, string value)
        {
            if (attributes.ContainsKey(key)) return false;

            attributes.Add(key, value);
            return true;
        }
    }
}
