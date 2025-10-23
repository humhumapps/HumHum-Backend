using HumHum.Backend.Attributes;
using MongoDB.Bson;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    public class UseCouponModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorOrderNotFound")]
        public string OrderId { get; set; }

        [Required(ErrorMessage = "errorCouponIsRequired")]
        public string Coupon { get; set; }
    }
}
