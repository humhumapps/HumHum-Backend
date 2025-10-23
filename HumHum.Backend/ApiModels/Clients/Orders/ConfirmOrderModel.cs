using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    public class ConfirmOrderModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorOrderNotFound")]
        public string OrderId { get; set; }

        [Required(ErrorMessage = "errorProductsIsRequired")]
        public string Products { get; set; }

        [StringLength(4000)]
        public string Note { get; set; }
    }
}
