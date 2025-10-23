using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.TechnicalSupport;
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

namespace HumHum.Backend.Areas.Admins.Pages.TechnicalSupport
{
    public class CaptainsSupportTicketsCategoriesModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<CaptainSupportTicketCategory> repository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [BindProperty]
        public AddSupportTicketCategoryViewModel AddCategoryViewModel { get; set; }

        [BindProperty]
        public EditSupportTicketCategoryViewModel EditCategoryViewModel { get; set; }

        public List<CaptainSupportTicketCategory> Categories { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public CaptainsSupportTicketsCategoriesModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<CaptainSupportTicketCategory> repository,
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

            ProjectionDefinition<CaptainSupportTicketCategory> projection = Builders<CaptainSupportTicketCategory>.Projection.Exclude(c => c.Subcategories);

            SortDefinition<CaptainSupportTicketCategory> sort = Builders<CaptainSupportTicketCategory>.Sort.Ascending(sc => sc.Position);

            Categories = await repository.GetAllAsync(projection, sort);

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(AddCategoryViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            CaptainSupportTicketCategory category = new CaptainSupportTicketCategory()
            {
                ArabicName = AddCategoryViewModel.ArabicName,
                EnglishName = AddCategoryViewModel.EnglishName,
                Position = AddCategoryViewModel.Position,
                Subcategories = new List<CaptainSupportTicketSubcategory>()
            };

            DatabaseOperationResult operationResult = await repository.InsertOneAsync(category);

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

                if (innerException.IndexOf(CaptainSupportTicketCategory.ArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddCategoryViewModel.ArabicName), localizer["errorDuplicateCategoryArabicName"].Value);
                }
                else if (innerException.IndexOf(CaptainSupportTicketCategory.EnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddCategoryViewModel.EnglishName), localizer["errorDuplicateCategoryEnglishName"].Value);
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
            var validationContext = new ValidationContext(EditCategoryViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId categoryId = new ObjectId(EditCategoryViewModel.Id);

            Expression<Func<CaptainSupportTicketCategory, bool>> filter = cs => cs.Id == categoryId;

            CaptainSupportTicketCategory category = await repository.GetOneAsync(filter);

            if (category == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCategoryNotFound" , localizer["errorCategoryNotFound"].Value }
                };

                return new JsonResult(response);
            }

            var update = Builders<CaptainSupportTicketCategory>.Update
                .Set(cs => cs.ArabicName, EditCategoryViewModel.ArabicName)
                .Set(cs => cs.EnglishName, EditCategoryViewModel.EnglishName)
                .Set(cs => cs.Position, EditCategoryViewModel.Position);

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

                if (innerException.IndexOf(CaptainSupportTicketCategory.ArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditCategoryViewModel.ArabicName), localizer["errorDuplicateCategoryArabicName"].Value);
                }
                else if (innerException.IndexOf(CaptainSupportTicketCategory.EnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditCategoryViewModel.EnglishName), localizer["errorDuplicateCategoryEnglishName"].Value);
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
                Message = localizer["errorCategoryNotFound"],
                TargetArea = "Admins",
                TargetPage = "TechnicalSupport/CaptainsSupportTicketsCategories"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId categoryId = new ObjectId(Id);

            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("_id", categoryId);

            bool doesExist = await repository.CountAsync(filter) > 0;

            if (!doesExist)
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            DatabaseOperationResult operationResult = await deletionRepository.DeleteAsync<CaptainSupportTicketCategory>(filter);

            if (operationResult.Result)
            {
                return RedirectToPage("/TechnicalSupport/CaptainsSupportTicketsCategories", new { area = "Admins" });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
