using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Shared.Accounts;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages.Account
{
    [ValidateGoogleReCaptcha]
    public class ResetPasswordModel : PageModel
    {
        [BindProperty(SupportsGet = true)]
        public ResetPasswordViewModel ViewModel { get; set; }

        public ActionResult OnGet([FromServices] IStringLocalizer<SharedResource> localizer, string id = null, string code = null)
        {
            if (id == null || code == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorResetLink"],
                    TargetArea = "Admins",
                    TargetPage = "Login"
                };

                return RedirectToPage("/Message", messageModel);
            }

            ViewModel.Id = id;
            ViewModel.Code = code;

            return Page();
        }

        public async Task<JsonResult> OnPost([FromServices] IServiceProvider serviceProvider,
            [FromServices] IDatabaseRepository<Admin> adminsRepository, [FromServices] IRedisDatabaseRepository redis,
            [FromServices] IEncryptionService encryptionService, [FromServices] IStringLocalizer<SharedResource> localizer)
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

            string forgotPasswordId = string.Format(Const.Global.ForgotPasswordKey, ViewModel.Id);

            var cachedToken = await redis.Database.StringGetAsync(forgotPasswordId);

            if (cachedToken.IsNullOrEmpty)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string>
                {
                    { "errorResetLink" , localizer["errorResetLink"] }
                };

                return new JsonResult(response);
            }

            string hashedToken = await encryptionService.HashSHA512Async(token: ViewModel.Code);

            if (hashedToken != cachedToken)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string>
                {
                    { "errorResetLink" , localizer["errorResetLink"] }
                };

                return new JsonResult(response);
            }

            var passwordHasher = new PasswordHasher<Admin>();

            var hashedPassword = await Task.Run(() => passwordHasher.HashPassword(null, ViewModel.Password));

            ObjectId adminId = new ObjectId(ViewModel.Id);

            string email = ViewModel.Email.ToLower();

            var filter = Builders<Admin>.Filter.Where(a => a.Id == adminId && a.Email == email);

            var update = Builders<Admin>.Update.Set(a => a.Password, value: hashedPassword);

            DatabaseOperationResult operationResult = await adminsRepository.UpdateOneAsync(filter: filter, update: update);

            if (operationResult.Result && operationResult.IsModified)
            {
                await redis.Database.KeyDeleteAsync(ViewModel.Id);

                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = true,
                    Message = localizer["passwordReseted"],
                    TargetArea = "Admins",
                    TargetPage = "/Account/Login"
                };

                response.Result = true;
                response.Url = Url.Page("/Message", messageModel);
            }
            else
            {
                string errorMessage = operationResult.Result ? "errorIncorrectEmail" : "errorGeneral";

                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { errorMessage, localizer[errorMessage].Value }
                };
            }

            return new JsonResult(response);
        }
    }
}
