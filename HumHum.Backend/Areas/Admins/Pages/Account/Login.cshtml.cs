using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Shared.Accounts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages.Account
{
    [ValidateGoogleReCaptcha]
    public class LoginModel : PageModel
    {
        [BindProperty]
        public LoginViewModel ViewModel { get; set; }

        public void OnGet()
        {
        }

        public async Task<JsonResult> OnPost([FromServices] IServiceProvider serviceProvider,
            [FromServices] IDatabaseRepository<Admin> adminsRepository,
            [FromServices] IStringLocalizer<SharedResource> localizer,
            string ReturnUrl = null)
        {
            var validationContext = new ValidationContext(ViewModel, serviceProvider, null);

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            ContentResponse response = new ContentResponse();

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            string email = ViewModel.Email.ToLowerInvariant();

            Expression<Func<Admin, bool>> filter = a => a.Email == email;

            Admin admin = await adminsRepository.GetOneAsync(filter: filter);

            if (admin == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorAdminNotFound" , localizer["errorAdminNotFound"].Value }
                };

                return new JsonResult(response);
            }

            var passwordHasher = new PasswordHasher<Admin>();

            var result = await Task.Run(() => passwordHasher.VerifyHashedPassword(admin, admin.Password, ViewModel.Password));

            if (result != PasswordVerificationResult.Failed)
            {
                UpdateDefinition<Admin> update = Builders<Admin>.Update
                    .Set(a => a.Language, Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName);

                if (result == PasswordVerificationResult.SuccessRehashNeeded)
                {
                    string newPassword = passwordHasher.HashPassword(admin, ViewModel.Password);

                    admin.Password = newPassword;

                    filter = a => a.Id == admin.Id;

                    update = update.Set(a => a.Password, newPassword);
                }

                await adminsRepository.UpdateOneAsync(filter, update);

                var userIdentity = new ClaimsIdentity(authenticationType: Const.Global.AdminsScheme, nameType: ClaimTypes.Name, roleType: Const.Global.AdminRole);

                userIdentity.AddClaim(claim: new Claim(Const.Parameters.Id, admin.Id.ToString()));
                userIdentity.AddClaim(claim: new Claim(ClaimTypes.Name, admin.Name));
                userIdentity.AddClaim(claim: new Claim(ClaimTypes.Email, admin.Email));
                userIdentity.AddClaim(claim: new Claim(Const.Parameters.PhotoUrl, admin.ProfilePhoto ?? ""));
                userIdentity.AddClaim(claim: new Claim(ClaimTypes.NameIdentifier, email));
                userIdentity.AddClaim(claim: new Claim(ClaimTypes.Role, Const.Global.AdminRole));

                ClaimsPrincipal principal = new ClaimsPrincipal(userIdentity);
                await HttpContext.SignInAsync(Const.Global.AdminsScheme, principal, new AuthenticationProperties { IsPersistent = ViewModel.RememberMe });

                response.Result = true;
                response.Url = string.IsNullOrWhiteSpace(ReturnUrl) ? Url.Page("/Index", new { area = "Admins" }) : Url.Content(ReturnUrl);

                return new JsonResult(response);
            }

            response.Result = false;
            response.Errors = new Dictionary<string, string> {
                { "errorIncorrectCredentials" , localizer["errorIncorrectCredentials"].Value }
            };

            return new JsonResult(response);
        }
    }
}
