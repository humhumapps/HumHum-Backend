namespace HumHum.Backend.ApiModels.Grubtech.Orders
{
    public class GrubtechPaymentSettlement
    {
        public GrubtechPaymentMethod Method { get; set; }

        public GrubtechMoney Money { get; set; }

        public string Notes { get; set; }
    }
}
