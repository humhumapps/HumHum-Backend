namespace HumHum.Backend.ApiModels.Grubtech.Orders
{
    public class GrubtechDiscount
    {
        public GrubtechMoney Amount { get; set; }

        public string Code { get; set; }

        public GrubtechDiscountType Type { get; set; }
    }
}
