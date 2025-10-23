namespace HumHum.Backend.ApiModels.Essaly.Orders
{
    public class EssalyCreateReceipt
    {
        public EssalyReceiptsParams Params { get; set; }

        public int TransId { get; set; }

        public int UserId { get; set; }

        public int Client { get; set; }

        public string Version { get; set; }
    }
}
