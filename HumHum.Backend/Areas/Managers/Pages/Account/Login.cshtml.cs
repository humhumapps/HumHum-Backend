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

namespace HumHum.Backend.Areas.Managers.Pages.Account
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
            [FromServices] IDatabaseRepository<Company> companiesRepository,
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

            Expression<Func<Company, bool>> filter = c => c.ManagerEmail == email;

            Company company = await companiesRepository.GetOneAsync(filter: filter);

            if (company == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorAccountNotFound" , localizer["errorAccountNotFound"].Value }
                };

                return new JsonResult(response);
            }

            var passwordHasher = new PasswordHasher<Company>();

            var result = await Task.Run(() => passwordHasher.VerifyHashedPassword(company, company.ManagerPassword, ViewModel.Password));

            if (result != PasswordVerificationResult.Failed)
            {
                UpdateDefinition<Company> update = Builders<Company>.Update
                    .Set(c => c.ManagerLanguage, Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName);

                if (result == PasswordVerificationResult.SuccessRehashNeeded)
                {
                    string newPassword = passwordHasher.HashPassword(company, ViewModel.Password);

                    company.ManagerPassword = newPassword;

                    filter = c => c.Id == company.Id;

                    update = update.Set(c => c.ManagerPassword, newPassword);
                }

                await companiesRepository.UpdateOneAsync(filter, update);

                var userIdentity = new ClaimsIdentity(authenticationType: Const.Global.ManagersScheme, nameType: ClaimTypes.Name, roleType: Const.Global.ManagerRole);

                userIdentity.AddClaim(claim: new Claim(Const.Parameters.Id, company.Id.ToString()));
                userIdentity.AddClaim(claim: new Claim(ClaimTypes.Name, company.ManagerName));
                userIdentity.AddClaim(claim: new Claim(ClaimTypes.Email, company.ManagerEmail));
                userIdentity.AddClaim(claim: new Claim(ClaimTypes.NameIdentifier, email));
                userIdentity.AddClaim(claim: new Claim(ClaimTypes.Role, Const.Global.ManagerRole));

                ClaimsPrincipal principal = new ClaimsPrincipal(userIdentity);
                await HttpContext.SignInAsync(Const.Global.ManagersScheme, principal, new AuthenticationProperties { IsPersistent = ViewModel.RememberMe });

                response.Result = true;
                response.Url = string.IsNullOrWhiteSpace(ReturnUrl) ? Url.Page("/Index", new { area = "Managers" }) : Url.Content(ReturnUrl);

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
