using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    public class OrderDispatch
    {
        public int DispatchCount { get; set; }

        public List<CaptainDispatchInfo> Captains { get; set; } = new();

        public List<CaptainOrderResponse> Responses { get; set; } = new();

        public List<CaptainOrderTransfer> Transfers { get; set; } = new();
    }
}
