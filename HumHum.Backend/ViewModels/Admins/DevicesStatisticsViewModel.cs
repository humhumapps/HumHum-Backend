using HumHum.Backend.DataModels;
using MongoDB.Driver.Linq;
using System.Collections.Generic;
using System.Linq;

namespace HumHum.Backend.ViewModels.Admins
{
    public class DevicesStatisticsViewModel
    {
        public DeviceType DeviceType { get; set; }

        public int Users { get; set; }

        public static int GetDevicesCount(DeviceType deviceType, List<DevicesStatisticsViewModel> devices) => devices
            .Where(d => d.DeviceType == deviceType).Sum(d => d.Users);
    }
}
