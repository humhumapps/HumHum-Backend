using System;

namespace HumHum.Backend.Misc
{
    public static class WorkScheduleUtils
    {
        public static bool ValidateWorkingShift(DateTime start, DateTime end)
        {
            TimeOnly startTime = new TimeOnly(start.Hour, start.Minute);

            TimeOnly endTime = new TimeOnly(end.Hour, end.Minute);

            return startTime != endTime;
        }
    }
}
