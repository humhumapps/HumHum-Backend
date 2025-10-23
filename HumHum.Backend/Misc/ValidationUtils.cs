using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace HumHum.Backend.Misc
{
    public class ValidationUtils
    {
        public static LocalizedValidationResult TryValidateObject(ValidationContext validationContext)
        {
            List<ValidationResult> validationResults = new List<ValidationResult>();

            bool result = Validator.TryValidateObject(validationContext.ObjectInstance, validationContext, validationResults, true);

            LocalizedValidationResult validationResult;

            if (result)
            {
                validationResult = new LocalizedValidationResult() { Result = true };
            }
            else
            {
                var localizer = validationContext.GetService<IStringLocalizer<SharedResource>>();

                validationResult = new LocalizedValidationResult()
                {
                    Result = false,
                    Errors = validationResults.Where(e => e.ErrorMessage != null)
                    .ToDictionary(e => e.MemberNames.FirstOrDefault() ?? e.ErrorMessage, e => localizer[e.ErrorMessage].Value)
                };
            }

            return validationResult;
        }
    }
}
