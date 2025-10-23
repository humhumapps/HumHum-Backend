using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Shared.Accounts;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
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

namespace HumHum.Backend.Areas.Admins.Pages.Captains
{
    public class AccountsDeletionModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<CaptainAccountDeletionReason> repository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [BindProperty]
        public AddAccountDeletionReasonViewModel AddAccountDeletionReasonViewModel { get; set; }

        [BindProperty]
        public EditAccountDeletionReasonViewModel EditAccountDeletionReasonViewModel { get; set; }

        public List<CaptainAccountDeletionReason> AccountsDeletionReasons { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public AccountsDeletionModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<CaptainAccountDeletionReason> repository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.repository = repository;
            this.localizer = localizer;

            var claims = httpContext.HttpContext.User;

            LoggedInAdmin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Const.Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Const.Parameters.PhotoUrl).Value,
            };
        }

        public async Task<IActionResult> OnGet()
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool isAuthorized = Admin.AccountType == AdminAccountType.SystemManager;

            if (!isAuthorized)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorUnAuthorizedAccess"],
                    TargetArea = "Admins",
                    TargetPage = "/Account/Logout"
                };

                return RedirectToPage(pageName: "/Message", routeValues: messageModel);
            }

            SortDefinition<CaptainAccountDeletionReason> sort = Builders<CaptainAccountDeletionReason>.Sort.Ascending(ca => ca.Position);

            AccountsDeletionReasons = await repository.GetAllAsync(sort: sort);

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(AddAccountDeletionReasonViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            CaptainAccountDeletionReason accountDeletionReason = new CaptainAccountDeletionReason()
            {
                ArabicName = AddAccountDeletionReasonViewModel.ArabicName,
                EnglishName = AddAccountDeletionReasonViewModel.EnglishName,
                Position = AddAccountDeletionReasonViewModel.Position
            };

            DatabaseOperationResult operationResult = await repository.InsertOneAsync(accountDeletionReason);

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

                if (innerException.IndexOf(CaptainAccountDeletionReason.ArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddAccountDeletionReasonViewModel.ArabicName), localizer["errorDuplicateAccountDeletionArabicName"].Value);
                }
                else if (innerException.IndexOf(CaptainAccountDeletionReason.EnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddAccountDeletionReasonViewModel.EnglishName), localizer["errorDuplicateAccountDeletionEnglishName"].Value);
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

        public async Task<JsonResult> OnPostEdit([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(EditAccountDeletionReasonViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId accountDeletionReasonId = new ObjectId(EditAccountDeletionReasonViewModel.Id);

            Expression<Func<CaptainAccountDeletionReason, bool>> filter = ca => ca.Id == accountDeletionReasonId;

            CaptainAccountDeletionReason accountDeletionReason = await repository.GetOneAsync(filter);

            if (accountDeletionReason == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorAccountDeletionReasonNotFound" , localizer["errorAccountDeletionReasonNotFound"].Value }
                };

                return new JsonResult(response);
            }

            var update = Builders<CaptainAccountDeletionReason>.Update
                .Set(ca => ca.ArabicName, EditAccountDeletionReasonViewModel.ArabicName)
                .Set(ca => ca.EnglishName, EditAccountDeletionReasonViewModel.EnglishName)
                .Set(ca => ca.Position, EditAccountDeletionReasonViewModel.Position);

            DatabaseOperationResult operationResult = await repository.UpdateOneAsync(filter, update);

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

                if (innerException.IndexOf(CaptainAccountDeletionReason.ArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditAccountDeletionReasonViewModel.ArabicName), localizer["errorDuplicateAccountDeletionArabicName"].Value);
                }
                else if (innerException.IndexOf(CaptainAccountDeletionReason.EnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditAccountDeletionReasonViewModel.EnglishName), localizer["errorDuplicateAccountDeletionEnglishName"].Value);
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

        public async Task<IActionResult> OnPostDelete([FromForm] string Id,
            [FromServices] IDeletionTransactionalRepository deletionRepository)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorAccountDeletionReasonNotFound"],
                TargetArea = "Admins",
                TargetPage = "Captains/AccountsDeletion"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId accountDeletionReasonId = new ObjectId(Id);

            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("_id", accountDeletionReasonId);

            bool doesExist = await repository.CountAsync(filter) > 0;

            if (!doesExist)
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            DatabaseOperationResult operationResult = await deletionRepository.DeleteAsync<CaptainAccountDeletionReason>(filter);

            if (operationResult.Result)
            {
                return RedirectToPage("/Captains/AccountsDeletion", new { area = "Admins" });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
