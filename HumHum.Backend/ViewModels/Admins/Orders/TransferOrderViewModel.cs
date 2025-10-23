using HumHum.Backend.Attributes;

namespace HumHum.Backend.ViewModels.Admins.Orders
{
    public class TransferOrderViewModel
    {
        [DatabaseObjectId(isRequired: true, ErrorMessage = "errorOrderNotFound")]
        public string OrderId { get; set; }

        [DatabaseObjectId(isRequired: true, ErrorMessage = "errorCaptainNotFound")]
        public string CaptainId { get; set; }
    }
}
