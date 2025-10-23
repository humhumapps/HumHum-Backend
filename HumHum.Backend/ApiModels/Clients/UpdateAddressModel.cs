using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using MongoDB.Driver.GeoJsonObjectModel;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Clients
{
    public class UpdateAddressModel : IValidatableObject
    {
        [Required(ErrorMessage = "errorAddressRequired")]
        [DatabaseObjectId(true, ErrorMessage = "errorInvalidAddress")]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorAddressTypeRequired")]
        public AddressType AddressType { get; set; }

        public string OtherAddressType { get; set; }

        [Required(ErrorMessage = "errorAddressRequired")]
        public string Address { get; set; }

        [Required(ErrorMessage = "errorAddressLocationRequired")]
        public GeoJsonPoint<GeoJson2DGeographicCoordinates> Location { get; set; }

        public string Description { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (AddressType == AddressType.Other && string.IsNullOrWhiteSpace(OtherAddressType))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorOtherAddressTypeTitleRequired"]);
            }
        }
    }
}
