using System;

namespace HumHum.Backend.ViewModels.Admins.Orders
{
    public class CaptainDispatchInfoViewModel
    {
        public string Name { get; set; }

        public string MobileNumber { get; set; }

        public string ProfilePhoto { get; set; }

        public int? CurrentDispatchCount { get; set; }

        public DateTime? SentTime { get; set; }

        public double? Latitude { get; set; }

        public double? Longitude { get; set; }

        public DateTime? LastLocationUpdate { get; set; }
    }
}
