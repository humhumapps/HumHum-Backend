using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.ViewModels.Admins
{
    public class AddApiKeyViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "errorRequiredField")]
        public string Name { get; set; }

        public string Role { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Role != Global.GrubtechApiKeyRole && Role != Global.EssalyApiKeyRole)
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorApiKeyRole"]);
            }
        }
    }
}
