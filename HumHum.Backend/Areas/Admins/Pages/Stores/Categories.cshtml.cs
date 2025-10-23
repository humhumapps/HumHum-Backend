using HumHum.Backend.ApiModels.CITC;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.Services;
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
using System.Linq;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages.Stores
{
    public class CategoriesModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<StoreCategory> repository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [BindProperty]
        public AddStoreCategoryViewModel AddStoreCategoryViewModel { get; set; }

        [BindProperty]
        public EditStoreCategoryViewModel EditStoreCategoryViewModel { get; set; }

        public List<StoreCategory> StoresCategories { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public CategoriesModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<StoreCategory> repository,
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

            bool? isAuthorized = Admin?.IsAuthorized(Admin.StoresCategoriesPermission);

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

            SortDefinition<StoreCategory> sort = Builders<StoreCategory>.Sort.Ascending(sc => sc.Position);

            StoresCategories = await repository.GetAllAsync(sort: sort);

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider,
            [FromServices] IFilesService filesService, [FromServices] IStorageService storageService)
        {
            var validationContext = new ValidationContext(AddStoreCategoryViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId storeCategoryId = ObjectId.GenerateNewId();

            string fileName = filesService.CreateFileName(storeCategoryId.ToString(), AddStoreCategoryViewModel.Image);

            (bool result, string url) imageUploadResult = await storageService.StoreFileAsync(storageService
                .GetConfiguration().StoresContainer, fileName, AddStoreCategoryViewModel.Image);

            if (!imageUploadResult.result)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { nameof(AddStoreCategoryViewModel.Image) , localizer["errorUploadStoreCategoryImage"].Value }
                };

                return new JsonResult(response);
            }

            StoreCategory storeCategory = new StoreCategory()
            {
                Id = storeCategoryId,
                ArabicName = AddStoreCategoryViewModel.ArabicName,
                EnglishName = AddStoreCategoryViewModel.EnglishName,
                Position = AddStoreCategoryViewModel.Position,
                Image = imageUploadResult.url,
                IsActive = AddStoreCategoryViewModel.IsActive,
                CITCAuthorityId = AddStoreCategoryViewModel.CITCAuthorityId,
                CITCCategoryId = AddStoreCategoryViewModel.CITCCategoryId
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

                if (innerException.IndexOf(StoreCategory.ArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddStoreCategoryViewModel.ArabicName), localizer["errorDuplicateCategoryArabicName"].Value);
                }
                else if (innerException.IndexOf(StoreCategory.EnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddStoreCategoryViewModel.EnglishName), localizer["errorDuplicateCategoryEnglishName"].Value);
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

        public async Task<JsonResult> OnPostEdit([FromServices] IServiceProvider serviceProvider,
            [FromServices] IFilesService filesService, [FromServices] IStorageService storageService,
            [FromServices] IStoresRepository storesRepository)
        {
            var validationContext = new ValidationContext(EditStoreCategoryViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId storeCategoryId = new ObjectId(EditStoreCategoryViewModel.Id);

            Expression<Func<StoreCategory, bool>> filter = s => s.Id == storeCategoryId;

            StoreCategory storeCategory = await repository.GetOneAsync(filter);

            if (storeCategory == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCategoryNotFound" , localizer["errorCategoryNotFound"].Value }
                };

                return new JsonResult(response);
            }

            string imageUrl;

            if (EditStoreCategoryViewModel.Image != null)
            {
                string fileName = filesService.CreateFileName(storeCategoryId.ToString(), EditStoreCategoryViewModel.Image);

                (bool result, string url) imageUploadResult = await storageService.StoreFileAsync(storageService
                    .GetConfiguration().StoresContainer, fileName, EditStoreCategoryViewModel.Image);

                if (!imageUploadResult.result)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { "errorUploadStoreCategoryImage" , localizer["errorUploadStoreCategoryImage"].Value }
                };

                    return new JsonResult(response);
                }

                imageUrl = imageUploadResult.url;
            }
            else
            {
                imageUrl = null;
            }

            DatabaseOperationResult operationResult = await storesRepository.UpdateStoreCategoryAsync(storeCategoryId, EditStoreCategoryViewModel, imageUrl);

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

                if (innerException.IndexOf(StoreCategory.ArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditStoreCategoryViewModel.ArabicName), localizer["errorDuplicateCategoryArabicName"].Value);
                }
                else if (innerException.IndexOf(StoreCategory.EnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditStoreCategoryViewModel.EnglishName), localizer["errorDuplicateCategoryEnglishName"].Value);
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
                TargetPage = "Stores/Categories"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId storeId = new ObjectId(Id);

            FilterDefinition<StoreCategory> filter = Builders<StoreCategory>.Filter.Eq(s => s.Id, storeId);

            StoreCategory storeCategory = await repository.GetOneAsync(filter);

            if (storeCategory == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            FilterDefinition<BsonDocument> deleteionFilter = Builders<BsonDocument>.Filter.Eq("_id", storeId);

            DatabaseOperationResult operationResult = await deletionRepository.DeleteAsync<StoreCategory>(deleteionFilter);

            if (operationResult.Result)
            {
                string fileName = storeCategory.Image.Split("/").Last();

                await storageService.DeleteFileAsync(storageService
                                    .GetConfiguration().StoresContainer, fileName);

                return RedirectToPage("/Stores/Categories", new { area = "Admins" });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }

        public async Task<JsonResult> OnGetCITCAuthorities([FromServices] CITCService citcService, [FromQuery] string search, [FromQuery] string id = null)
        {
            return await lookupCITCData(citcService, CITCService.AuthoritiesListEndpoint, search, id);
        }

        public async Task<JsonResult> OnGetCITCCategories([FromServices] CITCService citcService, [FromQuery] string search, [FromQuery] string id = null)
        {
            return await lookupCITCData(citcService, CITCService.CategoriesListEndpoint, search, id);
        }

        private async Task<JsonResult> lookupCITCData(CITCService citcService, string endpoint, string search, string id)
        {
            CITCApiResponse<List<CITCDataItem>> apiResponse = await citcService.LookupData(endpoint);

            if (apiResponse == null || !apiResponse.Status)
            {
                return new JsonResult("[]");
            }

            List<CITCDataItem> regions;

            if (!string.IsNullOrWhiteSpace(id))
            {
                regions = apiResponse.Data.Where(r => r.Id == id).ToList();
            }
            else if (!string.IsNullOrEmpty(search))
            {
                regions = apiResponse.Data.Where(r => r.NameAr.Contains(search)
                    || r.NameEn.Contains(search, StringComparison.InvariantCultureIgnoreCase)).ToList();
            }
            else
            {
                regions = apiResponse.Data;
            }

            return new JsonResult(regions);
        }
    }
}
