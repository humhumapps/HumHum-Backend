using System;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Stores
{
    public class AddTaxIncomeViewModel
    {
        [Required(ErrorMessage = "errorRequiredField")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public DateTime PaymentTime { get; set; } = DateTime.Now;

        public string Note { get; set; }
    }
}
