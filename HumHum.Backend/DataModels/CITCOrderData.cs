using System;

namespace HumHum.Backend.DataModels
{
    public class CITCOrderData
    {
        public string CITCReferenceCode { get; set; }

        public DateTime? CreatedAtDate { get; set; }

        public DateTime? AcceptedAtDate { get; set; }

        public DateTime? AssignedToDriverAtDate { get; set; }

        public DateTime? ExecutedAtDate { get; set; }

        public DateTime? CancelledAtDate { get; set; }
    }
}
