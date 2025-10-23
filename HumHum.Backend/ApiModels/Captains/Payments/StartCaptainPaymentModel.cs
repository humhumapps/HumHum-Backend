using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Captains.Payments
{
    public class StartCaptainPaymentModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorAccountNotFound")]
        public string CaptainId { get; set; }

        [Required(ErrorMessage = "errorPaymentMethodRequired")]
        [RequiredEnum(ErrorMessage = "errorPaymentMethodRequired")]
        public PaymentMethod? PaymentMethod { get; set; }
    }
}
