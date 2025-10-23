using HumHum.Backend.DataModels;

namespace HumHum.Backend.Models
{
    public class CaptainFeesCalculations
    {
        public Order Order { get; set; }

        public CaptainDue CaptainDue { get; set; }

        public CaptainPayment CaptainPayment { get; set; }
    }
}
