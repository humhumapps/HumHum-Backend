using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Stores;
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

namespace HumHum.Backend.Areas.Admins.Pages.Stores
{
    public class WorkSchedulesModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<WorkScheduleCategory> repository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [BindProperty]
        public AddWorkScheduleViewModel AddWorkScheduleViewModel { get; set; }

        [BindProperty]
        public EditWorkScheduleViewModel EditWorkScheduleViewModel { get; set; }

        public List<WorkScheduleCategory> StoresCategories { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public WorkSchedulesModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<WorkScheduleCategory> repository,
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

            bool? isAuthorized = Admin?.IsAuthorized(Admin.WorkSchedulesPermission);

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

            StoresCategories = await repository.GetAllAsync();

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(AddWorkScheduleViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            WorkScheduleCategory storeCategory = new WorkScheduleCategory()
            {
                ArabicName = AddWorkScheduleViewModel.ArabicName,
                EnglishName = AddWorkScheduleViewModel.EnglishName,
                Saturday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(AddWorkScheduleViewModel.Saturday),
                Sunday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(AddWorkScheduleViewModel.Sunday),
                Monday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(AddWorkScheduleViewModel.Monday),
                Tuesday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(AddWorkScheduleViewModel.Tuesday),
                Wednesday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(AddWorkScheduleViewModel.Wednesday),
                Thursday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(AddWorkScheduleViewModel.Thursday),
                Friday = StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(AddWorkScheduleViewModel.Friday)
            };

            DatabaseOperationResult operationResult = await repository.InsertOneAsync(storeCategory);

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

                if (innerException.IndexOf(WorkScheduleCategory.ArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddWorkScheduleViewModel.ArabicName), localizer["errorDuplicateWorkScheduleArabicName"].Value);
                }
                else if (innerException.IndexOf(WorkScheduleCategory.EnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddWorkScheduleViewModel.EnglishName), localizer["errorDuplicateWorkScheduleEnglishName"].Value);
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
            var validationContext = new ValidationContext(EditWorkScheduleViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId workScheduleCategoryId = new ObjectId(EditWorkScheduleViewModel.Id);

            Expression<Func<WorkScheduleCategory, bool>> filter = ws => ws.Id == workScheduleCategoryId;

            WorkScheduleCategory workSchedule = await repository.GetOneAsync(filter);

            if (workSchedule == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCategoryNotFound" , localizer["errorCategoryNotFound"].Value }
                };

                return new JsonResult(response);
            }

            UpdateDefinition<WorkScheduleCategory> update = Builders<WorkScheduleCategory>.Update
                .Set(ws => ws.ArabicName, EditWorkScheduleViewModel.ArabicName)
                .Set(ws => ws.EnglishName, EditWorkScheduleViewModel.EnglishName)
                .Set(ws => ws.Saturday, StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(EditWorkScheduleViewModel.Saturday))
                .Set(ws => ws.Sunday, StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(EditWorkScheduleViewModel.Sunday))
                .Set(ws => ws.Monday, StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(EditWorkScheduleViewModel.Monday))
                .Set(ws => ws.Tuesday, StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(EditWorkScheduleViewModel.Tuesday))
                .Set(ws => ws.Wednesday, StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(EditWorkScheduleViewModel.Wednesday))
                .Set(ws => ws.Thursday, StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(EditWorkScheduleViewModel.Thursday))
                .Set(ws => ws.Friday, StoreWorkScheduleViewModel.PrepareStoreWorkSchedule(EditWorkScheduleViewModel.Friday));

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

                if (innerException.IndexOf(WorkScheduleCategory.ArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditWorkScheduleViewModel.ArabicName), localizer["errorDuplicateWorkScheduleArabicName"].Value);
                }
                else if (innerException.IndexOf(WorkScheduleCategory.EnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditWorkScheduleViewModel.EnglishName), localizer["errorDuplicateWorkScheduleEnglishName"].Value);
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
                Message = localizer["errorWorkScheduleNotFound"],
                TargetArea = "Admins",
                TargetPage = "Stores/WorkSchedules"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId workScheduleCategoryId = new ObjectId(Id);

            FilterDefinition<WorkScheduleCategory> filter = Builders<WorkScheduleCategory>.Filter.Eq(ws => ws.Id, workScheduleCategoryId);

            WorkScheduleCategory workSchedule = await repository.GetOneAsync(filter);

            if (workSchedule == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            FilterDefinition<BsonDocument> deleteionFilter = Builders<BsonDocument>.Filter.Eq("_id", workScheduleCategoryId);

            DatabaseOperationResult operationResult = await deletionRepository.DeleteAsync<WorkScheduleCategory>(deleteionFilter);

            if (operationResult.Result)
            {
                return RedirectToPage("/Stores/WorkSchedules", new { area = "Admins" });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
