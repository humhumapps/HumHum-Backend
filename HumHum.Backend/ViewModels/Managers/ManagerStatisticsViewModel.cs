using HumHum.Backend.ViewModels.Shared.Captains;
using HumHum.Backend.ViewModels.Shared.Orders;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Managers
{
    public class ManagerStatisticsViewModel
    {
        public long AllOrdersCount { get; set; }

        public long CompletedOrdersCount { get; set; }

        public long PendingOrdersCount { get; set; }

        public long CancelledOrdersCount { get; set; }

        public List<OrderStatistics> LastWeekOrders { get; set; }

        public List<OrderStatistics> LastMonthOrders { get; set; }

        public List<OrderStatistics> LastYearOrders { get; set; }

        public List<CaptainInfoViewModel> Captains { get; set; }
    }
}
