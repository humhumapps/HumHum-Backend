using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ViewModels.Shared.Clients
{
    public class EditClientViewModel
    {
        [DatabaseObjectId(isRequired: true, ErrorMessage = "errorClientNotFound")]
        public string Id { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public AccountStatus AccountStatus { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public string Name { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        public Gender Gender { get; set; }

        [Required(ErrorMessage = "errorRequiredField")]
        [InternationalMobileNumber(true, "SA")]
        public string MobileNumber { get; set; }

        [EmailAddress(ErrorMessage = "errorInvalidEmail")]
        public string Email { get; set; }

        [Password(false, 6, 16, false)]
        public string Password { get; set; }

        [PasswordEquality(false, "Password")]
        public string PasswordConfirmation { get; set; }

        public IFormFile ProfilePhoto { get; set; }

        public string ProfilePhotoUrl { get; set; }
    }
}
