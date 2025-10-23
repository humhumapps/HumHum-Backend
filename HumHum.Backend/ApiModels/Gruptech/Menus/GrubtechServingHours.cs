using HumHum.Backend.DataModels;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace HumHum.Backend.ApiModels.Grubtech.Menus
{
    public class GrubtechServingHours
    {
        [JsonProperty("dayOfWeek")]
        public DayOfWeek DayOfWeek { get; set; }

        [JsonProperty("timePeriods")]
        public List<GrubtechTimePeriod> TimePeriods { get; set; }

        public StoreWorkSchedule GetWorkSchedule()
        {
            if (TimePeriods?.Count < 1)
            {
                return null;
            }

            StoreWorkSchedule workSchedule;

            if (TimePeriods.Count == 1)
            {
                workSchedule = new StoreWorkSchedule()
                {
                    ScheduleType = ScheduleType.OneShift,
                    FirstShiftStart = DateTime.ParseExact(TimePeriods[0].Start, "H:m", CultureInfo.InvariantCulture),
                    FirstShiftEnd = DateTime.ParseExact(TimePeriods[0].End, "H:m", CultureInfo.InvariantCulture),
                };
            }
            else
            {
                workSchedule = new StoreWorkSchedule()
                {
                    ScheduleType = ScheduleType.TwoShifts,
                    FirstShiftStart = DateTime.ParseExact(TimePeriods[0].Start, "H:m", CultureInfo.InvariantCulture),
                    FirstShiftEnd = DateTime.ParseExact(TimePeriods[0].End, "H:m", CultureInfo.InvariantCulture),
                    SecondShiftStart = DateTime.ParseExact(TimePeriods[1].Start, "H:m", CultureInfo.InvariantCulture),
                    SecondShiftEnd = DateTime.ParseExact(TimePeriods[2].End, "H:m", CultureInfo.InvariantCulture),
                };
            }

            return workSchedule;
        }
    }
}
