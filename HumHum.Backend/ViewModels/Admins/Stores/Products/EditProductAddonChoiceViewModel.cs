using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Stores.Products
{
    public class EditProductAddonChoiceViewModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorProductAddonChoiceNotFound")]
        public string Id { get; set; }

        [DatabaseObjectId(true, ErrorMessage = "errorCategoryNotFound")]
        public string ProductsCategoryId { get; set; }

        [DatabaseObjectId(true, ErrorMessage = "errorProductNotFound")]
        public string ProductId { get; set; }

        [DatabaseObjectId(true, ErrorMessage = "errorProductAddonNotFound")]
        public string ProductAddonId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool IsPaid { get; set; }

        public decimal Price { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool ActiveByDefault { get; set; }
    }
}
