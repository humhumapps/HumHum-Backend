namespace HumHum.Backend.ApiModels.Grubtech.Orders
{
    public class GrubtechPrice
    {
        public GrubtechMoney UnitPrice { get; set; }

        public GrubtechMoney DiscountAmount { get; set; }

        public GrubtechMoney TaxAmount { get; set; }

        public GrubtechMoney TotalPrice { get; set; }
    }
}
