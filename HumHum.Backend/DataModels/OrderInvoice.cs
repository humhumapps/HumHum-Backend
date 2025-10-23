using System;

namespace HumHum.Backend.DataModels
{
    public class OrderInvoice : DatabaseDocument
    {
        public string Url { get; set; }

        public DateTime Time { get; set; }
    }
}
