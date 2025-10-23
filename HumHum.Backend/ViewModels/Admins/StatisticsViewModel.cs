using HumHum.Backend.ViewModels.Shared.Captains;
using HumHum.Backend.ViewModels.Shared.Orders;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Admins
{
    public class StatisticsViewModel
    {
        public long ClientsCount => ClientsAndroidDevicesCount + ClientsiOSDevicesCount;

        public long ClientsAndroidDevicesCount { get; set; }

        public long ClientsiOSDevicesCount { get; set; }

        public long CaptainsCount => CaptainsAndroidDevicesCount + CaptainsiOSDevicesCount;

        public long CaptainsAndroidDevicesCount { get; set; }

        public long CaptainsiOSDevicesCount { get; set; }

        public long EmployeesCount => EmployeesAndroidDevicesCount + EmployeesiOSDevicesCount;

        public long EmployeesAndroidDevicesCount { get; set; }

        public long EmployeesiOSDevicesCount { get; set; }

        public long AllAndroidDevicesCount => ClientsAndroidDevicesCount + CaptainsAndroidDevicesCount + EmployeesAndroidDevicesCount;

        public long AlliOSDevicesCount => ClientsiOSDevicesCount + CaptainsiOSDevicesCount + EmployeesiOSDevicesCount;

        public long StoresCount { get; set; }

        public long BranchesCount { get; set; }

        public long AllOrdersCount { get; set; }

        public long CompletedOrdersCount { get; set; }

        public long PendingOrdersCount { get; set; }

        public long CancelledOrdersCount { get; set; }

        public decimal TotalIncome { get; set; }

        public List<OrderStatistics> LastWeekOrders { get; set; }

        public List<OrderStatistics> LastMonthOrders { get; set; }

        public List<OrderStatistics> LastYearOrders { get; set; }

        public List<CaptainInfoViewModel> Captains { get; set; }
    }
}
