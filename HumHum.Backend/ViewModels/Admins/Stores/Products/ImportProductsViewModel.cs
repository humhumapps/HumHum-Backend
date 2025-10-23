using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Stores.Products
{
    public class ImportProductsViewModel
    {
        [Required(ErrorMessage = "errorRequiredField")]
        public IFormFile ProductsCategories { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public IFormFile Products { get; set; }

        public IFormFile ProductsAddons { get; set; }

        public IFormFile ProductsAddonsChoices { get; set; }
    }
}
