using HumHum.Backend.DataModels;

namespace HumHum.Backend.ApiModels.Captains.Orders
{
    public class AcceptedOrderModel
    {
        public Captain Captain { get; set; }

        public CaptainOrderSummary Order { get; set; }
    }
}
