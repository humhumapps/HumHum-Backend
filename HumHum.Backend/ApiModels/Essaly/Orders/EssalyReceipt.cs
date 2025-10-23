using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Essaly.Orders
{
    public class EssalyReceipt
    {
        public int VendorId { get; set; }

        public int CustomerId { get; set; }

        public string ReceiptNo { get; set; }

        public string ReceiptDate { get; set; }

        public string Cashier { get; set; }

        public int Currency { get; set; }

        public decimal Total { get; set; }

        public decimal Net { get; set; }

        public decimal Discount { get; set; }

        public decimal Amount { get; set; }

        public decimal Vat { get; set; }

        public decimal TotalAmount { get; set; }

        public bool Gst { get; set; }

        public int PaymentType { get; set; }

        public string Mpm { get; set; }

        public decimal AmountPaid { get; set; }

        public decimal Change { get; set; }

        public string Remark { get; set; }

        public string Payload { get; set; }

        public int Status { get; set; }

        public int CreatedBy { get; set; }

        public List<EssalyReceiptProduct> ReceiptLines { get; set; }
    }
}
