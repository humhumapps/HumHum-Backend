using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Orders;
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

namespace HumHum.Backend.Areas.Admins.Pages.Orders
{
    public class CaptainsCancellationReasonsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<CaptainOrderCancellationReason> repository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [BindProperty]
        public AddOrderCancellationReasonViewModel AddCancellationReasonViewModel { get; set; }

        [BindProperty]
        public EditOrderCancellationReasonViewModel EditCancellationReasonViewModel { get; set; }

        public List<CaptainOrderCancellationReason> CancellationReasons { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public CaptainsCancellationReasonsModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<CaptainOrderCancellationReason> repository,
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

            SortDefinition<CaptainOrderCancellationReason> sort = Builders<CaptainOrderCancellationReason>.Sort.Ascending(co => co.Position);

            CancellationReasons = await repository.GetAllAsync(sort: sort);

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(AddCancellationReasonViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            CaptainOrderCancellationReason cancellationReason = new CaptainOrderCancellationReason()
            {
                ArabicName = AddCancellationReasonViewModel.ArabicName,
                EnglishName = AddCancellationReasonViewModel.EnglishName,
                Position = AddCancellationReasonViewModel.Position
            };

            DatabaseOperationResult operationResult = await repository.InsertOneAsync(cancellationReason);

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

                if (innerException.IndexOf(CaptainOrderCancellationReason.ArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddCancellationReasonViewModel.ArabicName), localizer["errorDuplicateReasonArabicName"].Value);
                }
                else if (innerException.IndexOf(CaptainOrderCancellationReason.EnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddCancellationReasonViewModel.EnglishName), localizer["errorDuplicateReasonEnglishName"].Value);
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
            var validationContext = new ValidationContext(EditCancellationReasonViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId cancellationReasonId = new ObjectId(EditCancellationReasonViewModel.Id);

            Expression<Func<CaptainOrderCancellationReason, bool>> filter = co => co.Id == cancellationReasonId;

            CaptainOrderCancellationReason cancellationReason = await repository.GetOneAsync(filter);

            if (cancellationReason == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCancellationReasonNotFound" , localizer["errorCancellationReasonNotFound"].Value }
                };

                return new JsonResult(response);
            }

            var update = Builders<CaptainOrderCancellationReason>.Update
                .Set(co => co.ArabicName, EditCancellationReasonViewModel.ArabicName)
                .Set(co => co.EnglishName, EditCancellationReasonViewModel.EnglishName)
                .Set(co => co.Position, EditCancellationReasonViewModel.Position);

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

                if (innerException.IndexOf(CaptainOrderCancellationReason.ArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditCancellationReasonViewModel.ArabicName), localizer["errorDuplicateReasonArabicName"].Value);
                }
                else if (innerException.IndexOf(CaptainOrderCancellationReason.EnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditCancellationReasonViewModel.EnglishName), localizer["errorDuplicateReasonEnglishName"].Value);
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
                Message = localizer["errorCancellationReasonNotFound"],
                TargetArea = "Admins",
                TargetPage = "Orders/CaptainsCancellationReasons"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId cancellationReasonId = new ObjectId(Id);

            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("_id", cancellationReasonId);

            bool doesExist = await repository.CountAsync(filter) > 0;

            if (!doesExist)
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            DatabaseOperationResult operationResult = await deletionRepository.DeleteAsync<CaptainOrderCancellationReason>(filter);

            if (operationResult.Result)
            {
                return RedirectToPage("/Orders/CaptainsCancellationReasons", new { area = "Admins" });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
