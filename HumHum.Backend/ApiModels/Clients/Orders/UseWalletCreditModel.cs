using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    public class UseWalletCreditModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorOrderNotFound")]
        public string OrderId { get; set; }

        [Required(ErrorMessage = "errorWalletAmountIsRequired")]
        public decimal Amount { get; set; }
    }
}
