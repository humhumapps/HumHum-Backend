using HumHum.Backend.DataModels;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Grubtech.Menus
{
    public class GrubtechCategory
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("background")]
        public GrubtechCategoryBackground Background { get; set; }

        [JsonProperty("name")]
        public GrubtechMultiLingualText Name { get; set; }

        [JsonProperty("description")]
        public GrubtechMultiLingualText Description { get; set; }

        [JsonProperty("servingHours")]
        public List<GrubtechServingHours> ServingHours { get; set; }

        [JsonProperty("items")]
        public List<string> Items { get; set; }

        public WorkSchedule GetWorkSchedule()
        {
            if (ServingHours?.Count < 1)
            {
                return null;
            }

            WorkSchedule workSchedule = new WorkSchedule();

            foreach (GrubtechServingHours servingHours in ServingHours)
            {
                switch (servingHours.DayOfWeek)
                {
                    case DayOfWeek.Saturday:
                        workSchedule.Saturday = servingHours.GetWorkSchedule();
                        break;
                    case DayOfWeek.Sunday:
                        workSchedule.Sunday = servingHours.GetWorkSchedule();
                        break;
                    case DayOfWeek.Monday:
                        workSchedule.Monday = servingHours.GetWorkSchedule();
                        break;
                    case DayOfWeek.Tuesday:
                        workSchedule.Tuesday = servingHours.GetWorkSchedule();
                        break;
                    case DayOfWeek.Wednesday:
                        workSchedule.Wednesday = servingHours.GetWorkSchedule();
                        break;
                    case DayOfWeek.Thursday:
                        workSchedule.Thursday = servingHours.GetWorkSchedule();
                        break;
                    case DayOfWeek.Friday:
                        workSchedule.Friday = servingHours.GetWorkSchedule();
                        break;
                }
            }

            return workSchedule;
        }
    }
}
