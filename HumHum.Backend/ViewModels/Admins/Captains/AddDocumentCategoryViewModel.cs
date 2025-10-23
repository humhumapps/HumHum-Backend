using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Captains
{
    public class AddDocumentCategoryViewModel
    {
        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public int Position { get; set; }
    }
}
