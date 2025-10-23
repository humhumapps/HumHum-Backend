using System;

namespace HumHum.Backend.Misc
{
    public class CronUtils
    {
        public static string ConvertFromPeriodRecurrence(TimeSpan periodRecurrence)
        {
            if (periodRecurrence.Hours >= 1)
            {
                if (periodRecurrence.Seconds != 0) throw new ArgumentException("Seconds not allowed when hours are specified.");

                return $"{periodRecurrence.Minutes} */{periodRecurrence.Hours} * * *";
            }

            if (periodRecurrence.Minutes >= 1)
            {
                if (periodRecurrence.Seconds != 0) throw new ArgumentException("Seconds not allowed when minutes are specified.");

                return $"*/{periodRecurrence.Minutes} * * * *";
            }

            if (periodRecurrence.TotalMinutes < 1)
            {
                return $"*/{periodRecurrence.Seconds} * * * * *";
            }

            return $"*/1 * * * *";
        }
    }
}
