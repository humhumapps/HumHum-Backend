using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Misc;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace HumHum.Backend.ViewModels.Admins.Reports
{
    public class ReportViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "errorRequiredField")]
        public ReportType? ReportType { get; set; }

        public ContractedStoresReportTarget? ContractedStoresReportTarget { get; set; }

        [DatabaseObjectId(false, ErrorMessage = "errorInvalidValue")]
        public string TargetCaptain { get; set; }

        public List<string> TargetStores { get; set; }

        [DatabaseObjectId(false, ErrorMessage = "errorInvalidValue")]
        public string TargetStore { get; set; }

        public OrderStatus? OrderStatus { get; set; }

        public string PaymentMethod { get; set; }

        public OrderStatus? TimeFieldOrderStatus { get; set; }

        public bool HasTimeRange { get; set; }

        public DateTime? From { get; set; }

        public DateTime? To { get; set; }

        public bool DownloadReport { get; set; } = true;

        public bool EmailReport { get; set; }

        [BindProperty(BinderType = typeof(CommaSeparatedModelBinder))]
        public string[] Emails { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

            switch (ReportType)
            {
                case Reports.ReportType.ContractedStoresAccountingReport:
                    switch (ContractedStoresReportTarget)
                    {
                        case Reports.ContractedStoresReportTarget.MultipleStores:
                            if (TargetStores == null)
                            {
                                yield return new ValidationResult(localizer["errorSelectOneStore"], new string[] { nameof(TargetStores) });
                            }

                            ValidationResult validationError = TargetStores?.Select(s =>
                            {
                                var validationResult = new DatabaseObjectId(true).GetValidationResult(s, validationContext);

                                if (validationResult != null && validationResult != ValidationResult.Success)
                                {
                                    return validationResult;
                                }

                                return null;
                            })?.FirstOrDefault(v => v != null && v != ValidationResult.Success);

                            if (validationError != null)
                            {
                                yield return validationError;
                            }
                            break;
                        case Reports.ContractedStoresReportTarget.SpecificStore:
                            if (string.IsNullOrWhiteSpace(TargetStore))
                            {
                                yield return new ValidationResult(localizer["errorSelectStore"], new string[] { nameof(TargetStore) });
                            }

                            var validationResult = new DatabaseObjectId(true).GetValidationResult(TargetStore, validationContext);

                            if (validationResult != ValidationResult.Success)
                            {
                                yield return new ValidationResult(localizer["errorSelectStore"], new string[] { nameof(TargetStore) });
                            }
                            break;
                        case null:
                            yield return new ValidationResult(localizer["errorSelectContractedStoresReportTarget"], new string[] { nameof(ContractedStoresReportTarget) });
                            break;
                    }
                    break;
                case Reports.ReportType.OneCaptainAccountingReport:
                    if (string.IsNullOrWhiteSpace(TargetCaptain))
                    {
                        yield return new ValidationResult(localizer["errorSelectCaptain"], new string[] { nameof(TargetCaptain) });
                    }
                    break;
                case Reports.ReportType.OneStoreAccountingReport:
                    if (string.IsNullOrWhiteSpace(TargetStore))
                    {
                        yield return new ValidationResult(localizer["errorSelectStore"], new string[] { nameof(TargetStore) });
                    }
                    break;
            }

            if (HasTimeRange)
            {
                if (From == null)
                {
                    yield return new ValidationResult(localizer["errorSelectStartDate"], new string[] { nameof(From) });
                }

                if (To == null)
                {
                    yield return new ValidationResult(localizer["errorSelectEndDate"], new string[] { nameof(To) });
                }

                if (From >= To)
                {
                    yield return new ValidationResult(localizer["errorDateRange"], new string[] { nameof(To) });
                }

                if (ReportType == Reports.ReportType.OrdersReport && TimeFieldOrderStatus == null)
                {
                    yield return new ValidationResult(localizer["errorOrderTimeField"], new string[] { nameof(TimeFieldOrderStatus) });
                }
            }

            if (!DownloadReport && !EmailReport)
            {
                yield return new ValidationResult(localizer["errorSelectReportDeliveryMethod"]);
            }

            if (EmailReport)
            {
                if (Emails == null || !Emails.Any())
                {
                    yield return new ValidationResult(localizer["errorRequiredField"], new string[] { nameof(Emails) });
                }

                EmailAddressAttribute emailValidationAttribute = new EmailAddressAttribute();

                bool invalidEmailValue = Emails
                    .Any(email => email == null || !emailValidationAttribute.IsValid(email));

                if (invalidEmailValue)
                {
                    yield return new ValidationResult(localizer["errorInvalidEmails"], new string[] { nameof(Emails) });
                }

                IEnumerable<string> allEmails = Emails.Select(e => e.ToLowerInvariant());

                if (allEmails.GroupBy(e => e).Any(c => c.Count() > 1))
                {
                    yield return new ValidationResult(localizer["errorDuplicateEmail"], new string[] { nameof(Emails) });
                }
            }
        }
    }
}
