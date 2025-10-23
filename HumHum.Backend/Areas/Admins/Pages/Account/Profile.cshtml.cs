using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Shared.Accounts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages.Account
{
    public class ProfileModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> repository;

        [BindProperty]
        public ProfileViewModel ViewModel { get; set; }

        public Admin Admin { get; set; }

        public ProfileModel(IDatabaseRepository<Admin> repository, IHttpContextAccessor httpContext)
        {
            this.repository = repository;

            var claims = httpContext.HttpContext.User;

            Admin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Const.Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Const.Parameters.PhotoUrl).Value,
            };
        }

        public async Task<IActionResult> OnGet()
        {
            Expression<Func<Admin, bool>> filter = a => a.Id == Admin.Id;

            Admin savedAdminData = await repository.GetOneAsync(filter);

            if (savedAdminData == null)
            {
                await HttpContext.SignOutAsync(Const.Global.AdminsScheme);

                return Redirect("/Admins/Account/Login");
            }

            ViewModel = new ProfileViewModel()
            {
                Id = savedAdminData.Id.ToString(),
                Name = savedAdminData.Name,
                MobileNumber = savedAdminData.MobileNumber,
                Email = savedAdminData.Email,
                ProfilePhotoUrl = savedAdminData.ProfilePhoto,
            };

            return Page();
        }

        public async Task<IActionResult> OnPost([FromServices] IDatabaseRepository<Admin> adminsRepository,
            [FromServices] IStorageService storageService, [FromServices] IFilesService filesService,
            [FromServices] IServiceProvider serviceProvider, [FromServices] IStringLocalizer<SharedResource> localizer)
        {
            var validationContext = new ValidationContext(ViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            if (ViewModel.Id != Admin.Id.ToString())
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorUnauthoraizedProfileEdit", localizer["errorUnauthoraizedProfileEdit"].Value }
                };

                return new JsonResult(response);
            }

            var update = Builders<Admin>.Update
                .Set(a => a.Name, ViewModel.Name)
                .Set(a => a.MobileNumber, ViewModel.MobileNumber)
                .Set(a => a.ProfilePhoto, ViewModel.ProfilePhotoUrl)
                .Set(a => a.Email, ViewModel.Email.ToLowerInvariant());

            if (!string.IsNullOrWhiteSpace(ViewModel.Password))
            {
                var passwordHasher = new PasswordHasher<Admin>();

                string hashedPassword = await Task.Run(() => passwordHasher.HashPassword(Admin, ViewModel.Password));

                update = update.Set(a => a.Password, hashedPassword);
            }

            if (ViewModel.ProfilePhoto != null)
            {
                string fileName = filesService.CreateFileName(id: ViewModel.Id, file: ViewModel.ProfilePhoto);

                var storeUserPhoto = await storageService.StoreFileAsync(containerName: storageService.GetConfiguration().AdminsContainer,
                    fileName: fileName, ViewModel.ProfilePhoto, true);

                if (storeUserPhoto.result)
                {
                    update = update.Set(a => a.ProfilePhoto, storeUserPhoto.url);
                }
            }

            Expression<Func<Admin, bool>> filter = a => a.Id == Admin.Id;

            DatabaseOperationResult operationResult = await adminsRepository.UpdateOneAsync(filter, update);

            if (operationResult.Result)
            {
                response.Result = true;

                return new JsonResult(response);
            }
            else
            {
                MongoWriteException ex = operationResult.Error as MongoWriteException;

                string innerException = ex?.InnerException?.ToString() ?? "";

                KeyValuePair<string, string> errorMessage;

                if (innerException.IndexOf(Admin.MobileNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(ViewModel.MobileNumber), localizer["errorDuplicateAdminMobileNumber"].Value);
                }
                else if (innerException.IndexOf(Admin.EmailUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(ViewModel.Email), localizer["errorDuplicateAdminEmail"].Value);
                }
                else
                {
                    errorMessage = new("errorGeneral", localizer["errorGeneral"].Value);
                }

                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { errorMessage }
                };

                return new JsonResult(response);
            }
        }
    }
}
