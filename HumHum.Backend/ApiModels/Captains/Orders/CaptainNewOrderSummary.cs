using HumHum.Backend.DataModels;
using Newtonsoft.Json;

namespace HumHum.Backend.ApiModels.Captains.Orders
{
    public class CaptainNewOrderSummary : CaptainOrderSummary
    {
        [JsonIgnore]
        public OrderDispatch OrderDispatch { get; set; }

        public bool IsTransferredOrder { get; set; }
    }
}
