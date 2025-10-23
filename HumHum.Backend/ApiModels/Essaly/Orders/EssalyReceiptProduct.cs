namespace HumHum.Backend.ApiModels.Essaly.Orders
{
    public class EssalyReceiptProduct
    {
        public int ReceiptId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; }

        public decimal Price { get; set; }

        public bool Gst { get; set; }

        public int PromoType { get; set; }

        public decimal Discount { get; set; }

        public decimal Total { get; set; }

        public int Qty { get; set; }

        public decimal Amount { get; set; }

        public string Remark { get; set; }

        public int Status { get; set; }

        public int CreatedBy { get; set; }
    }
}
