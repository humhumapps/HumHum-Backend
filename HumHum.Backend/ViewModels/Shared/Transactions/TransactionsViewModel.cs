using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Shared.Transactions
{
    public class TransactionsViewModel
    {
        public TransactionsSummary Summary { get; set; }

        public (long count, IReadOnlyList<TransactionViewModel> documents) Transactions { get; set; }
    }
}
