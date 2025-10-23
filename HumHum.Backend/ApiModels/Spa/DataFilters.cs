namespace HumHum.Backend.ApiModels.Spa
{
    public class DataFilters
    {
        public bool NotAcceptedOrders { get; set; }

        public bool AcceptedByCaptain { get; set; }

        public bool CaptainPickedUp { get; set; }

        public bool CaptainDroppedOff { get; set; }

        public bool CanceledByClient { get; set; }

        public bool CanceledByCaptain { get; set; }

        public bool NoCaptainsFound { get; set; }

        public OrderTimeFilter OrdersTimeFilter { get; set; }

        public CaptainFilter CaptainsFilter { get; set; }
    }
}
