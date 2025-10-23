using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Stores
{
    public class AddStoreCategoryViewModel
    {
        [Required(ErrorMessage = "errorRequiredField")]
        public string CITCAuthorityId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string CITCCategoryId { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public int Position { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public IFormFile Image { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public bool IsActive { get; set; }
    }
}
