using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Stores;
using HumHum.Backend.ViewModels.Admins.Stores.Products;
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
    public class ProductsCategoriesModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<Store> storesRepository;
        private readonly IDatabaseRepository<StoreProducts> storesProductsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "id")]
        public string Id { get; set; } = "";

        [BindProperty]
        public AddProductCategoryViewModel AddProductCategoryViewModel { get; set; }

        [BindProperty]
        public EditProductCategoryViewModel EditProductCategoryViewModel { get; set; }

        public StoreDataViewModel StoreViewModel { get; set; }

        public List<StoreProducts> ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public ProductsCategoriesModel(IDatabaseRepository<Admin> adminsRepository, IDatabaseRepository<Store> storesRepository,
            IDatabaseRepository<StoreProducts> storesProductsRepository, IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.storesRepository = storesRepository;
            this.storesProductsRepository = storesProductsRepository;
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

            bool? isAuthorized = Admin?.IsAuthorized(Admin.StoresProductsPermission);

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

            ObjectId storeId = new ObjectId(Id);

            FilterDefinition<Store> filter = Builders<Store>.Filter.Eq(s => s.Id, storeId);

            ProjectionDefinition<Store, StoreDataViewModel> storeProjection = Builders<Store>.Projection.As<StoreDataViewModel>();

            StoreViewModel = await storesRepository.GetOneAsAsync(filter, storeProjection);

            if (StoreViewModel == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorStoreNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "Stores/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            FilterDefinition<StoreProducts> storeProductsFilter = Builders<StoreProducts>.Filter.Eq(s => s.StoreId, storeId);

            ProjectionDefinition<StoreProducts> projection = Builders<StoreProducts>.Projection.Exclude(sp => sp.Products);

            SortDefinition<StoreProducts> sort = Builders<StoreProducts>.Sort.Ascending(sp => sp.Position);

            ViewModel = await storesProductsRepository.GetManyAsync(storeProductsFilter, projection, sort);

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(AddProductCategoryViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId storeId = new ObjectId(AddProductCategoryViewModel.StoreId);

            StoreProducts storeCategory = new StoreProducts()
            {
                StoreId = storeId,
                CategoryArabicName = AddProductCategoryViewModel.ArabicName,
                CategoryEnglishName = AddProductCategoryViewModel.EnglishName,
                Products = new List<Product>(),
                Position = AddProductCategoryViewModel.Position,
                IsAvailable = AddProductCategoryViewModel.IsAvailable
            };

            DatabaseOperationResult operationResult = await storesProductsRepository.InsertOneAsync(storeCategory);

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

                if (innerException.IndexOf(StoreProducts.CategoryArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddProductCategoryViewModel.ArabicName), localizer["errorDuplicateCategoryArabicName"].Value);
                }
                else if (innerException.IndexOf(StoreProducts.CategoryEnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddProductCategoryViewModel.EnglishName), localizer["errorDuplicateCategoryEnglishName"].Value);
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
            var validationContext = new ValidationContext(EditProductCategoryViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId storeProductsId = new ObjectId(EditProductCategoryViewModel.Id);

            Expression<Func<StoreProducts, bool>> filter = sp => sp.Id == storeProductsId;

            StoreProducts storeCategory = await storesProductsRepository.GetOneAsync(filter);

            if (storeCategory == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCategoryNotFound" , localizer["errorCategoryNotFound"].Value }
                };

                return new JsonResult(response);
            }

            var update = Builders<StoreProducts>.Update
                .Set(sp => sp.CategoryArabicName, EditProductCategoryViewModel.ArabicName)
                .Set(sp => sp.CategoryEnglishName, EditProductCategoryViewModel.EnglishName)
                .Set(sp => sp.Position, EditProductCategoryViewModel.Position)
                .Set(sp => sp.IsAvailable, EditProductCategoryViewModel.IsAvailable);

            DatabaseOperationResult operationResult = await storesProductsRepository.UpdateOneAsync(filter, update);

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

                if (innerException.IndexOf(StoreProducts.CategoryArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditProductCategoryViewModel.ArabicName), localizer["errorDuplicateCategoryArabicName"].Value);
                }
                else if (innerException.IndexOf(StoreProducts.CategoryEnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditProductCategoryViewModel.EnglishName), localizer["errorDuplicateCategoryEnglishName"].Value);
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
                TargetPage = "Stores/Index"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId storeId = new ObjectId(Id);

            FilterDefinition<StoreProducts> filter = Builders<StoreProducts>.Filter.Eq(s => s.Id, storeId);

            StoreProducts storeProducts = await storesProductsRepository.GetOneAsync(filter);

            if (storeProducts == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            FilterDefinition<BsonDocument> deleteionFilter = Builders<BsonDocument>.Filter.Eq("_id", storeId);

            DatabaseOperationResult operationResult = await deletionRepository.DeleteAsync<StoreProducts>(deleteionFilter);

            if (operationResult.Result)
            {
                return RedirectToPage("/Stores/ProductsCategories", new { area = "Admins", id = storeProducts.StoreId });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
