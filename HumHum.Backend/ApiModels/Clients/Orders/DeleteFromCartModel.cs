using HumHum.Backend.Attributes;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    public class DeleteFromCartModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorOrderNotFound")]
        public string OrderId { get; set; }

        [DatabaseObjectId(true, ErrorMessage = "errorProductNotFound")]
        public string ProductId { get; set; }

        [DatabaseObjectId(true, ErrorMessage = "errorCartProductNotFound")]
        public string CartProductId { get; set; }
    }
}
