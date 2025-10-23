using Hangfire;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Captains;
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
    public class CategoriesModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<CaptainDocumentCategory> repository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [BindProperty]
        public AddDocumentCategoryViewModel AddDocumentCategoryViewModel { get; set; }

        [BindProperty]
        public EditDocumentCategoryViewModel EditDocumentCategoryViewModel { get; set; }

        public List<CaptainDocumentCategory> DocumentsCategories { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public CategoriesModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<CaptainDocumentCategory> repository,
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

            bool? isAuthorized = Admin?.IsAuthorized(Admin.CaptainsDocumentsCategoriesPermission);

            if (isAuthorized != true)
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

            SortDefinition<CaptainDocumentCategory> sort = Builders<CaptainDocumentCategory>.Sort.Ascending(cd => cd.Position);

            DocumentsCategories = await repository.GetAllAsync(sort: sort);

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(AddDocumentCategoryViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            CaptainDocumentCategory documentCategory = new CaptainDocumentCategory()
            {
                ArabicName = AddDocumentCategoryViewModel.ArabicName,
                EnglishName = AddDocumentCategoryViewModel.EnglishName,
                Position = AddDocumentCategoryViewModel.Position
            };

            DatabaseOperationResult operationResult = await repository.InsertOneAsync(documentCategory);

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

                if (innerException.IndexOf(CaptainDocumentCategory.ArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddDocumentCategoryViewModel.ArabicName), localizer["errorDuplicateCategoryArabicName"].Value);
                }
                else if (innerException.IndexOf(CaptainDocumentCategory.EnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddDocumentCategoryViewModel.EnglishName), localizer["errorDuplicateCategoryEnglishName"].Value);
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
            var validationContext = new ValidationContext(EditDocumentCategoryViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId documentCategoryId = new ObjectId(EditDocumentCategoryViewModel.Id);

            Expression<Func<CaptainDocumentCategory, bool>> filter = c => c.Id == documentCategoryId;

            CaptainDocumentCategory documentCategory = await repository.GetOneAsync(filter);

            if (documentCategory == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCategoryNotFound" , localizer["errorCategoryNotFound"].Value }
                };

                return new JsonResult(response);
            }

            var update = Builders<CaptainDocumentCategory>.Update
                .Set(c => c.ArabicName, EditDocumentCategoryViewModel.ArabicName)
                .Set(c => c.EnglishName, EditDocumentCategoryViewModel.EnglishName)
                .Set(c => c.Position, EditDocumentCategoryViewModel.Position);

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

                if (innerException.IndexOf(CaptainDocumentCategory.ArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditDocumentCategoryViewModel.ArabicName), localizer["errorDuplicateCategoryArabicName"].Value);
                }
                else if (innerException.IndexOf(CaptainDocumentCategory.EnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditDocumentCategoryViewModel.EnglishName), localizer["errorDuplicateCategoryEnglishName"].Value);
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
            [FromServices] IDeletionTransactionalRepository deletionRepository,
            [FromServices] IStorageService storageService)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorCategoryNotFound"],
                TargetArea = "Admins",
                TargetPage = "Captains/Categories"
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

            FilterDefinition<Captain> captainsFilter = Builders<Captain>.Filter.Empty;

            UpdateDefinition<Captain> captainsUpdate = Builders<Captain>.Update
                .PullFilter(c => c.Documents, d => d.CategoryId == categoryId);

            DatabaseOperationResult operationResult = await deletionRepository
                .DeleteThenUpdateAsync<CaptainDocumentCategory, Captain>(filter, captainsFilter, captainsUpdate);

            if (operationResult.Result)
            {
                BackgroundJob.Enqueue(() => storageService.DeleteFilesAsync(storageService
                    .GetConfiguration().CaptainsDocumentsContainer, Id));

                return RedirectToPage("/Captains/Categories", new { area = "Admins" });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
