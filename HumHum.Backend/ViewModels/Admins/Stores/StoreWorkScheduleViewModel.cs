using HumHum.Backend.DataModels;
using HumHum.Backend.Misc;
using HumHum.Backend.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Stores
{
    public class StoreWorkScheduleViewModel : IValidatableObject
    {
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

            if (ScheduleType == DataModels.ScheduleType.OneShift || ScheduleType == DataModels.ScheduleType.TwoShifts)
            {
                if (FirstShiftStart == null)
                {
                    yield return new ValidationResult(localizer["errorFirstShiftStart"], new string[] { nameof(FirstShiftStart) });
                }
                else if (FirstShiftEnd == null)
                {
                    yield return new ValidationResult(localizer["errorFirstShiftEnd"], new string[] { nameof(FirstShiftEnd) });
                }
                else
                {
                    bool validateFirstShift = WorkScheduleUtils.ValidateWorkingShift(FirstShiftStart.Value, FirstShiftEnd.Value);

                    if (!validateFirstShift)
                    {
                        yield return new ValidationResult(localizer["errorFirstShift"], new string[] { nameof(FirstShiftStart) });
                    }
                }
            }

            if (ScheduleType == DataModels.ScheduleType.TwoShifts)
            {
                if (SecondShiftStart == null)
                {
                    yield return new ValidationResult(localizer["errorSecondShiftStart"], new string[] { nameof(SecondShiftStart) });
                }
                else if (SecondShiftEnd == null)
                {
                    yield return new ValidationResult(localizer["errorSecondShiftEnd"], new string[] { nameof(SecondShiftEnd) });
                }
                else
                {
                    bool validateSecondShift = WorkScheduleUtils.ValidateWorkingShift(SecondShiftStart.Value, SecondShiftEnd.Value);

                    if (!validateSecondShift)
                    {
                        yield return new ValidationResult(localizer["errorSecondShift"], new string[] { nameof(SecondShiftStart) });
                    }
                }
            }
        }

        public static StoreWorkSchedule PrepareStoreWorkSchedule(StoreWorkScheduleViewModel model)
        {
            StoreWorkSchedule workSchedule;

            switch (model?.ScheduleType)
            {
                case DataModels.ScheduleType.OneShift:
                    workSchedule = new StoreWorkSchedule()
                    {
                        ScheduleType = DataModels.ScheduleType.OneShift,
                        FirstShiftStart = DateTime.SpecifyKind(model.FirstShiftStart.Value, DateTimeKind.Utc),
                        FirstShiftEnd = DateTime.SpecifyKind(model.FirstShiftEnd.Value, DateTimeKind.Utc),
                        SecondShiftStart = null,
                        SecondShiftEnd = null,
                    };
                    break;
                case DataModels.ScheduleType.TwoShifts:
                    workSchedule = new StoreWorkSchedule()
                    {
                        ScheduleType = DataModels.ScheduleType.TwoShifts,
                        FirstShiftStart = DateTime.SpecifyKind(model.FirstShiftStart.Value, DateTimeKind.Utc),
                        FirstShiftEnd = DateTime.SpecifyKind(model.FirstShiftEnd.Value, DateTimeKind.Utc),
                        SecondShiftStart = DateTime.SpecifyKind(model.SecondShiftStart.Value, DateTimeKind.Utc),
                        SecondShiftEnd = DateTime.SpecifyKind(model.SecondShiftEnd.Value, DateTimeKind.Utc),
                    };
                    break;
                case DataModels.ScheduleType.TwentyFourHours:
                    workSchedule = new StoreWorkSchedule()
                    {
                        ScheduleType = DataModels.ScheduleType.TwentyFourHours,
                        FirstShiftStart = null,
                        FirstShiftEnd = null,
                        SecondShiftStart = null,
                        SecondShiftEnd = null,
                    };
                    break;
                default:
                    workSchedule = null;
                    break;
            }

            return workSchedule;
        }
    }
}
