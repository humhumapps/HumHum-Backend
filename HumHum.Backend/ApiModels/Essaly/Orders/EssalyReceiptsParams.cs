using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Essaly.Orders
{
    public class EssalyReceiptsParams
    {
        public int Action { get; set; }

        public bool IsFromHumHum { get; set; }

        public string UserOs { get; set; }

        public List<EssalyReceipt> Receipts { get; set; }
    }
}
