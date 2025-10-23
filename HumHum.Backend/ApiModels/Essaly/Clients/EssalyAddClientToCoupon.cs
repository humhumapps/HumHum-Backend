using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Essaly.Clients
{
    public class EssalyAddClientToCoupon
    {
        [Required(ErrorMessage = "errorRequiredMobileNumber")]
        [InternationalMobileNumber(true, "SA", ErrorMessage = "errorInvalidMobileNumber")]
        public string MobileNumber { get; set; }

        [Required(ErrorMessage = "errorRequiredCouponName")]
        public string Coupon { get; set; }
    }
}
