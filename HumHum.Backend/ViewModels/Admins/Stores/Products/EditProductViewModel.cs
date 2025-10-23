using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Misc;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Stores.Products
{
    public class EditProductViewModel : IValidatableObject
    {
        [DatabaseObjectId(true, ErrorMessage = "errorProductNotFound")]
        public string Id { get; set; }

        [DatabaseObjectId(true, ErrorMessage = "errorCategoryNotFound")]
        public string ProductsCategoryId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        public int? Calories { get; set; }

        public string ArabicDescription { get; set; }

        public string EnglishDescription { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public DiscountType DiscountType { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public decimal DiscountAmount { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool IsAvailable { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public int Position { get; set; }

        public string ImageUrl { get; set; }

        public IFormFile Image { get; set; }

        public ScheduleType? ScheduleType { get; set; }

        [DataType(DataType.Time)]
        public DateTime? FirstShiftStart { get; set; }

        [DataType(DataType.Time)]
        public DateTime? FirstShiftEnd { get; set; }

        [DataType(DataType.Time)]
        public DateTime? SecondShiftStart { get; set; }

        [DataType(DataType.Time)]
        public DateTime? SecondShiftEnd { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            IStringLocalizer<SharedResource> localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

            if (string.IsNullOrWhiteSpace(ArabicDescription) != string.IsNullOrWhiteSpace(EnglishDescription))
            {
                yield return new ValidationResult(localizer["errorProductDescription"]);
            }

            if (Image == null && string.IsNullOrWhiteSpace(ImageUrl))
            {
                yield return new ValidationResult(localizer["errorProductImage"]);
            }

            if (ScheduleType == DataModels.ScheduleType.OneShift || ScheduleType == DataModels.ScheduleType.TwoShifts)
            {
                if (FirstShiftStart == null)
                {
                    yield return new ValidationResult(localizer["errorFirstShiftStart"], new string[] { nameof(FirstShiftStart) });
                }

                if (FirstShiftEnd == null)
                {
                    yield return new ValidationResult(localizer["errorFirstShiftEnd"], new string[] { nameof(FirstShiftEnd) });
                }

                bool validateFirstShift = WorkScheduleUtils.ValidateWorkingShift(FirstShiftStart.Value, FirstShiftEnd.Value);

                if (!validateFirstShift)
                {
                    yield return new ValidationResult(localizer["errorFirstShift"], new string[] { nameof(FirstShiftStart) });
                }
            }

            if (ScheduleType == DataModels.ScheduleType.TwoShifts)
            {
                if (SecondShiftStart == null)
                {
                    yield return new ValidationResult(localizer["errorSecondShiftStart"], new string[] { nameof(SecondShiftStart) });
                }

                if (SecondShiftEnd == null)
                {
                    yield return new ValidationResult(localizer["errorSecondShiftEnd"], new string[] { nameof(SecondShiftEnd) });
                }

                bool validateSecondShift = WorkScheduleUtils.ValidateWorkingShift(SecondShiftStart.Value, SecondShiftEnd.Value);

                if (!validateSecondShift)
                {
                    yield return new ValidationResult(localizer["errorSecondShift"], new string[] { nameof(SecondShiftStart) });
                }
            }
        }
    }
}
