using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Clients.Payments
{
    public class ConfirmOrderPaymentModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorOrderNotFound")]
        public string OrderId { get; set; }

        [Required(ErrorMessage = "errorPaymentMethodRequired")]
        public bool IsCash { get; set; }

        public string Note { get; set; }
    }
}
