namespace HumHum.Backend.ApiModels.Grubtech.Orders
{
    public class GrubtechCharges
    {
        public GrubtechMoney SubTotal { get; set; }

        public GrubtechMoney Total { get; set; }

        public GrubtechMoney DeliveryFee { get; set; }
    }
}
