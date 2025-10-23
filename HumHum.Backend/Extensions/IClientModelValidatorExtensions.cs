using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.Collections.Generic;

namespace HumHum.Backend.Extensions
{
    public static class IClientModelValidatorExtensions
    {
        public static bool MergeAttribute(this IClientModelValidator _, IDictionary<string, string> attributes, string key, string value)
        {
            if (attributes.ContainsKey(key)) return false;

            attributes.Add(key, value);
            return true;
        }
    }
}
