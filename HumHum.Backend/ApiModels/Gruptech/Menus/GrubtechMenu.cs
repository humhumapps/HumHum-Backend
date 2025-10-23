using Newtonsoft.Json;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Grubtech.Menus
{
    public class GrubtechMenu : IValidatableObject
    {
        [JsonProperty("id")]
        [Required(ErrorMessage = "errorRequired")]
        public string Id { get; set; }

        [JsonProperty("name")]
        public GrubtechMultiLingualText Name { get; set; }

        [JsonProperty("description")]
        public GrubtechMultiLingualText Description { get; set; }

        [JsonProperty("imageUrl")]
        public string ImageUrl { get; set; }

        [JsonProperty("currencyCode")]
        public string CurrencyCode { get; set; }

        [JsonProperty("storeIds")]
        [Required(ErrorMessage = "errorRequired")]
        public List<string> StoreIds { get; set; }

        [JsonProperty("externalData")]
        public string ExternalData { get; set; }

        [JsonProperty("items")]
        public List<GrubtechItem> Items { get; set; }

        [JsonProperty("modifierGroups")]
        public List<GrubtechModifierGroup> ModifierGroups { get; set; }

        [JsonProperty("categories")]
        public List<GrubtechCategory> Categories { get; set; }

        [JsonProperty("tags")]
        public List<string> Tags { get; set; }

        public bool IsEmpty()
        {
            return Categories?.Count < 1 || Items?.Count < 1;
        }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (StoreIds?.Count < 1)
            {
                yield return new ValidationResult("Store ids field is required", new string[] { nameof(StoreIds) });
            }

            if (CurrencyCode != "SAR")
            {
                yield return new ValidationResult("Unsupported currency", new string[] { nameof(CurrencyCode) });
            }
        }
    }
}
