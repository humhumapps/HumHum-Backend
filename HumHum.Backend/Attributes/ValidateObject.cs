using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace HumHum.Backend.Attributes
{
    public class ValidateObjectAttribute : ValidationAttribute
    {
        private string memberName;

        public ValidateObjectAttribute(string memberName)
        {
            this.memberName = memberName;
        }

        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            var results = new List<ValidationResult>();

            if (value == null)
            {
                return new ValidationResult(ErrorMessage, new string[] { memberName });
            }

            IServiceProvider serviceProvider = validationContext.GetService<IServiceProvider>();

            var context = new ValidationContext(value, serviceProvider, null);

            Validator.TryValidateObject(value, context, results, true);

            if (results.Count != 0)
            {
                return new ValidationResult(results[0].ErrorMessage, results[0].MemberNames.Select(m => $"{memberName}.{m}"));

                /*                var compositeResults = new CompositeValidationResult(ErrorMessage);

                                results.ForEach((v) =>
                                {
                                    compositeResults.AddResult(new ValidationResult(v.ErrorMessage, v.MemberNames.Select(m => $"{memberName}.{m}")));
                                });

                                return compositeResults;*/
            }

            return ValidationResult.Success;
        }
    }
    public class CompositeValidationResult : ValidationResult
    {
        private readonly List<ValidationResult> _results = new List<ValidationResult>();

        public IEnumerable<ValidationResult> Results
        {
            get
            {
                return _results;
            }
        }

        public CompositeValidationResult(string errorMessage) : base(errorMessage) { }

        public CompositeValidationResult(string errorMessage, IEnumerable<string> memberNames) : base(errorMessage, memberNames) { }
        protected CompositeValidationResult(ValidationResult validationResult) : base(validationResult) { }

        public void AddResult(ValidationResult validationResult)
        {
            _results.Add(validationResult);
        }
    }
}
