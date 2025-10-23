using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Shared.Clients
{
	public class AddClientDueViewModel : IValidatableObject
    {
        [DatabaseObjectId(isRequired: true, ErrorMessage = "errorClientNotFound")]
        public string ClientId { get; set; }

        [DatabaseObjectId(isRequired: false, ErrorMessage = "errorOrderNotFound")]
        public string OrderId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public DateTime TimeAdded { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "errorRequiredField")]
        public ClientDueType DueType { get; set; } = ClientDueType.WalletWithdrawal;

        public string OtherDueType { get; set; }

        public string Note { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DueType == ClientDueType.Other && string.IsNullOrWhiteSpace(OtherDueType))
            {
                var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

                yield return new ValidationResult(localizer["errorTransactionType"]);
            }
        }
    }
}
