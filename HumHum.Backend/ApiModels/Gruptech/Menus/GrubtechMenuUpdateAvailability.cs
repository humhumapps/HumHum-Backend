using Newtonsoft.Json;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Grubtech.Menus
{
    public class GrubtechMenuUpdateAvailability : IValidatableObject
    {
        [JsonProperty("storeId")]
        public List<string> StoreId { get; set; }

        [JsonProperty("availability")]
        public GrubtechItemAvailability Availability { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (StoreId?.Count < 1)
            {
                yield return new ValidationResult("Store id field is required", new string[] { nameof(StoreId) });
            }
        }
    }
}
