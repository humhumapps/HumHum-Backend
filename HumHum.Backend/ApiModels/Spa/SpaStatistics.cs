namespace HumHum.Backend.ApiModels.Spa
{
    public class SpaStatistics
    {
        public int ConfirmedOrders { get; set; }

        public int AcceptedOrders { get; set; }

        public int PickedUpOrders { get; set; }

        public int DroppedOffOrders { get; set; }

        public int CancelledOrders { get; set; }

        public int NoCaptainFoundOrders { get; set; }

/*        public int FreeCaptains { get; set; }

        public int CaptainsWithOneOrder { get; set; }

        public int CaptainsWithTwoOrders { get; set; }

        public int CaptainsWithSalary { get; set; }*/
    }
}
