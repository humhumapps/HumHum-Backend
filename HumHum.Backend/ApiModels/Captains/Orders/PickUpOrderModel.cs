using HumHum.Backend.Attributes;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace HumHum.Backend.ApiModels.Captains.Orders
{
    public class PickUpOrderModel : IValidatableObject
    {
        [DatabaseObjectId(true, ErrorMessage = "errorOrderNotFound")]
        public string OrderId { get; set; }

        public string ProductsPrice { get; set; }

        public IFormFile Invoice { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            bool isValidPrice = decimal.TryParse(ProductsPrice, NumberStyles.Float,
                CultureInfo.InvariantCulture, out decimal productsPrice);

            IStringLocalizer<SharedResource> localizer;

            if (!isValidPrice)
            {
                localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorInvalidInput"]);
            }
        }
    }
}
