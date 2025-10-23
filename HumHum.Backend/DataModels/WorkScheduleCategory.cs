using HumHum.Backend.Attributes;

namespace HumHum.Backend.DataModels
{
    [Collection("WorkScheduleCategories")]
    public class WorkScheduleCategory : DatabaseDocument
    {
        public const string ArabicNameUniqueIndex = "work_schedule_category_arabic_name_unique_index";
        public const string EnglishNameUniqueIndex = "work_schedule_category_english_name_unique_index";

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public StoreWorkSchedule Saturday { get; set; }

        public StoreWorkSchedule Sunday { get; set; }

        public StoreWorkSchedule Monday { get; set; }

        public StoreWorkSchedule Tuesday { get; set; }

        public StoreWorkSchedule Wednesday { get; set; }

        public StoreWorkSchedule Thursday { get; set; }

        public StoreWorkSchedule Friday { get; set; }
    }
}
