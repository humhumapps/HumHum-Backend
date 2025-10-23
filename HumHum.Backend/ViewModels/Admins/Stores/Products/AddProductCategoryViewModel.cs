using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Stores.Products
{
    public class AddProductCategoryViewModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorStoreNotFound")]
        public string StoreId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public int Position { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool IsAvailable { get; set; } = true;
    }
}
