using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Admins.Stores
{
    public class EditWorkScheduleViewModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorWorkScheduleNotFound")]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string ArabicName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string EnglishName { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [ValidateObject("Saturday", ErrorMessage = "errorRequiredField")]
        public StoreWorkScheduleViewModel Saturday { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [ValidateObject("Sunday", ErrorMessage = "errorRequiredField")]
        public StoreWorkScheduleViewModel Sunday { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [ValidateObject("Monday", ErrorMessage = "errorRequiredField")]
        public StoreWorkScheduleViewModel Monday { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [ValidateObject("Tuesday", ErrorMessage = "errorRequiredField")]
        public StoreWorkScheduleViewModel Tuesday { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [ValidateObject("Wednesday", ErrorMessage = "errorRequiredField")]
        public StoreWorkScheduleViewModel Wednesday { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [ValidateObject("Thursday", ErrorMessage = "errorRequiredField")]
        public StoreWorkScheduleViewModel Thursday { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [ValidateObject("Friday", ErrorMessage = "errorRequiredField")]
        public StoreWorkScheduleViewModel Friday { get; set; }
    }
}
