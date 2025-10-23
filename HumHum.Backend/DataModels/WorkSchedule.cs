using System;

namespace HumHum.Backend.DataModels
{
    public class WorkSchedule
    {
        public StoreWorkSchedule Saturday { get; set; }

        public StoreWorkSchedule Sunday { get; set; }

        public StoreWorkSchedule Monday { get; set; }

        public StoreWorkSchedule Tuesday { get; set; }

        public StoreWorkSchedule Wednesday { get; set; }

        public StoreWorkSchedule Thursday { get; set; }

        public StoreWorkSchedule Friday { get; set; }

        public StoreWorkSchedule GetDayOfWeekSchedule(DayOfWeek dayOfWeek)
        {
            StoreWorkSchedule workSchedule;

            switch (dayOfWeek)
            {
                case DayOfWeek.Saturday:
                    workSchedule = Saturday;
                    break;
                case DayOfWeek.Sunday:
                    workSchedule = Sunday;
                    break;
                case DayOfWeek.Monday:
                    workSchedule = Monday;
                    break;
                case DayOfWeek.Tuesday:
                    workSchedule = Tuesday;
                    break;
                case DayOfWeek.Wednesday:
                    workSchedule = Wednesday;
                    break;
                case DayOfWeek.Thursday:
                    workSchedule = Thursday;
                    break;
                case DayOfWeek.Friday:
                    workSchedule = Friday;
                    break;
                default:
                    workSchedule = null;
                    break;
            }

            return workSchedule;
        }
    }
}
