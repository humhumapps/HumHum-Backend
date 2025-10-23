using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Shared.Accounts;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages.Account
{
    [ValidateGoogleReCaptcha]
    public class ForgotPasswordModel : PageModel
    {
        [BindProperty]
        public ForgotPasswordViewModel ViewModel { get; set; }

        public void OnGet()
        {
        }

        public async Task<JsonResult> OnPost([FromServices] IServiceProvider serviceProvider,
            [FromServices] IDatabaseRepository<Admin> adminsRepository,
            [FromServices] IEncryptionService encryptionService, [FromServices] IRedisDatabaseRepository redis,
            [FromServices] IEmailSender emailSender, [FromServices] IStringLocalizer<SharedResource> localizer,
            [FromServices] IOptions<ServerConfiguration> serverConfiguration)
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

            Expression<Func<Admin, bool>> filter = a => a.Email == ViewModel.Email.ToLower();

            Admin admin = await adminsRepository.GetOneAsync(filter: filter);

            if (admin == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string>
                {
                    { nameof(ViewModel.Email) , localizer["errorIncorrectEmail"].Value }
                };

                return new JsonResult(response);
            }

            string token = await encryptionService.GenerateSecureTokenAsync(length: 36);
            string hashedToken = await encryptionService.HashSHA512Async(token: token);

            string forgotPasswordId = string.Format(Const.Global.ForgotPasswordKey, admin.Id.ToString());

            await redis.Database.StringSetAsync(forgotPasswordId, value: hashedToken, TimeSpan.FromHours(value: 1));

            var callbackUrl = Url.Page("/Account/ResetPassword", pageHandler: "", new { id = admin.Id, code = token, area = "Admins" }, protocol: "https");

            string messageTitle = string.Format(localizer["passwordRecoveryTitle"], localizer["appName"]);

            string appLogoUrl = $"{serverConfiguration.Value.WebsiteUrl}/images/black-logo.png";

            ForgotPasswordEmailViewModel emailViewModel = new ForgotPasswordEmailViewModel()
            {
                Title = messageTitle,
                AppName = localizer["appName"],
                SubTitle = localizer["forgotYourPassword"],
                RecoverPasswordMessage = localizer["recoverPasswordMessage"],
                EmailIgnoreMessage = localizer["emailIgnoreMessage"],
                ResetPassword = localizer["resetPassword"],
                CallbackUrl = callbackUrl,
                AppLogoUrl = appLogoUrl,
            };

            bool sendResponse = await emailSender.SendEmailAsync(emailAddress: ViewModel.Email,
                "ForgotPassword", emailViewModel);

            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = sendResponse,
                Message = localizer[sendResponse ? "emailSentMessage" : "errorGeneral"],
                TargetArea = "Admins",
                TargetPage = "/Account/Login"
            };

            response.Result = true;
            response.Url = Url.Page("/Message", messageModel);

            return new JsonResult(response);
        }
    }
}
