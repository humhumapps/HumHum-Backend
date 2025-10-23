using HumHum.Backend.Attributes;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    public class UpdateCartModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorOrderNotFound")]
        public string OrderId { get; set; }

        [DatabaseObjectId(true, ErrorMessage = "errorProductNotFound")]
        public string ProductId { get; set; }

        [DatabaseObjectId(true, ErrorMessage = "errorCartProductNotFound")]
        public string CartProductId { get; set; }

        public List<CartProductAddonModel> Addons { get; set; }

        [MinimumInteger(true, 1)]
        public int Count { get; set; }

        [StringLength(4000)]
        public string Note { get; set; }
    }
}
