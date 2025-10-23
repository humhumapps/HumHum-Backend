namespace HumHum.Backend.ApiModels.Grubtech.Orders
{
    public class GrubtechOrderDelivery
    {
        public string ReceiverName { get; set; }

        public string ReceiverMobileNumber { get; set; }

        public GrubtechLocation Location { get; set; }

        public string Notes { get; set; }

        public string PickupTime { get; set; }
    }
}
