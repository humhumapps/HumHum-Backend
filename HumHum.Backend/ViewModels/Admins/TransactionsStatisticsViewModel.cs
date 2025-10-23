using HumHum.Backend.ViewModels.Shared.Transactions;

namespace HumHum.Backend.ViewModels.Admins
{
    public class TransactionsStatisticsViewModel
    {
        public TransactionsStatistics CaptainsTransactions { get; set; }

        public TransactionsStatistics ClientsTransactions { get; set; }

        public TransactionsStatistics StoresTransactions { get; set; }

        public TransactionsStatistics AllTransactions { get; set; }
    }

    public class TransactionsStatistics
    {
        public TransactionsSummary LastWeekTransactions { get; set; }

        public TransactionsSummary LastMonthTransactions { get; set; }

        public TransactionsSummary LastYearTransactions { get; set; }

        public TransactionsSummary AllTransactions { get; set; }
    }
}
