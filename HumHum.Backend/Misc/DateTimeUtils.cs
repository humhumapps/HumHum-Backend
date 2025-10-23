using System;

namespace HumHum.Backend.Misc
{
    public class DateTimeUtils
    {
        public static bool IsInTimeOfDayRange(DateTime now, DateTime start, DateTime end)
        {
            DateTime.SpecifyKind(start, DateTimeKind.Utc);
            DateTime.SpecifyKind(end, DateTimeKind.Utc);

            TimeSpan startTime = new TimeSpan(start.Hour, start.Minute, 0);
            TimeSpan endTime = new TimeSpan(end.Hour, end.Minute, 0);

            if (startTime > endTime)
            {
                return now.TimeOfDay >= startTime || now.TimeOfDay < endTime;
            }
            else
            {
                return now.TimeOfDay >= startTime && now.TimeOfDay < endTime;
            }
        }
    }
}
