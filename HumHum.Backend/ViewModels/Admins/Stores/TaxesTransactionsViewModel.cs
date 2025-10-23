using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Admins.Stores
{
    public class TaxesTransactionsViewModel
    {
        public TaxesTransactionsSummary Summary { get; set; }

        public (long count, IReadOnlyList<TaxTransactionViewModel> documents) Taxes { get; set; }
    }
}
