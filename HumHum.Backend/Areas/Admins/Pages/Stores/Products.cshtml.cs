using HumHum.Backend.DataModels;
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
using System.Linq;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages.Stores
{
    public class ProductsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<StoreProducts> storesProductsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "id")]
        public string Id { get; set; } = "";

        [BindProperty]
        public ShowProductViewModel ShowViewModel { get; set; }

        [BindProperty]
        public AddProductViewModel AddProductViewModel { get; set; }

        [BindProperty]
        public EditProductViewModel EditProductViewModel { get; set; }

        public StoreProducts ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public ProductsModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<StoreProducts> storesProductsRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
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

            ObjectId storeProductsId = new ObjectId(Id);

            FilterDefinition<StoreProducts> filter = Builders<StoreProducts>.Filter.Eq(s => s.Id, storeProductsId);

            StoreProducts storeProducts = await storesProductsRepository.GetOneAsync(filter);

            if (storeProducts == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorCategoryNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "Stores/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            storeProducts.Products = storeProducts.Products.OrderBy(p => p.Position).ToList();

            ViewModel = storeProducts;

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider,
            [FromServices] IFilesService filesService, [FromServices] IStorageService storageService)
        {
            var validationContext = new ValidationContext(AddProductViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId storeProductsId = new ObjectId(AddProductViewModel.ProductsCategoryId);

            FilterDefinition<StoreProducts> filter = Builders<StoreProducts>.Filter.Eq(s => s.Id, storeProductsId);

            StoreProducts storeProducts = await storesProductsRepository.GetOneAsync(filter);

            if (storeProducts == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCategoryNotFound" , localizer["errorCategoryNotFound"].Value }
                };

                return new JsonResult(response);
            }

            ObjectId productId = ObjectId.GenerateNewId();

            string fileName = filesService.CreateFileName(productId.ToString(), AddProductViewModel.Image);

            (bool result, string url) imageUploadResult = await storageService.StoreFileAsync(storageService
                .GetConfiguration().ProductsContainer, fileName, AddProductViewModel.Image, true);

            if (!imageUploadResult.result)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { nameof(AddStoreCategoryViewModel.Image) , localizer["errorUploadProductImage"].Value }
                };

                return new JsonResult(response);
            }

            Product product = new Product()
            {
                Id = productId,
                ArabicName = AddProductViewModel.ArabicName,
                EnglishName = AddProductViewModel.EnglishName,
                ArabicDescription = AddProductViewModel.ArabicDescription,
                EnglishDescription = AddProductViewModel.EnglishDescription,
                Calories = AddProductViewModel.Calories,
                Price = AddProductViewModel.Price,
                Discount = new Discount() { DiscountType = AddProductViewModel.DiscountType, Amount = AddProductViewModel.DiscountAmount },
                Addons = new List<ProductAddon>(),
                IsAvailable = AddProductViewModel.IsAvailable,
                Position = AddProductViewModel.Position,
                Image = imageUploadResult.url
            };

            StoreWorkSchedule workSchedule;

            switch (AddProductViewModel.ScheduleType)
            {
                case ScheduleType.OneShift:
                    workSchedule = new StoreWorkSchedule()
                    {
                        ScheduleType = ScheduleType.OneShift,
                        FirstShiftStart = DateTime.SpecifyKind(AddProductViewModel.FirstShiftStart.Value, DateTimeKind.Utc),
                        FirstShiftEnd = DateTime.SpecifyKind(AddProductViewModel.FirstShiftEnd.Value, DateTimeKind.Utc),
                        SecondShiftStart = null,
                        SecondShiftEnd = null,
                    };
                    break;
                case ScheduleType.TwoShifts:
                    workSchedule = new StoreWorkSchedule()
                    {
                        ScheduleType = ScheduleType.TwoShifts,
                        FirstShiftStart = DateTime.SpecifyKind(AddProductViewModel.FirstShiftStart.Value, DateTimeKind.Utc),
                        FirstShiftEnd = DateTime.SpecifyKind(AddProductViewModel.FirstShiftEnd.Value, DateTimeKind.Utc),
                        SecondShiftStart = DateTime.SpecifyKind(AddProductViewModel.SecondShiftStart.Value, DateTimeKind.Utc),
                        SecondShiftEnd = DateTime.SpecifyKind(AddProductViewModel.SecondShiftEnd.Value, DateTimeKind.Utc),
                    };
                    break;
                case ScheduleType.TwentyFourHours:
                    workSchedule = new StoreWorkSchedule()
                    {
                        ScheduleType = ScheduleType.TwentyFourHours,
                        FirstShiftStart = null,
                        FirstShiftEnd = null,
                        SecondShiftStart = null,
                        SecondShiftEnd = null,
                    };
                    break;
                default:
                    workSchedule = null;
                    break;
            }

            product.WorkSchedule = workSchedule;

            UpdateDefinition<StoreProducts> update = Builders<StoreProducts>.Update.Push(sp => sp.Products, product);

            DatabaseOperationResult operationResult = await storesProductsRepository.UpdateOneAsync(filter, update);

            if (operationResult.Result)
            {
                response.Result = true;

                return new JsonResult(response);
            }
            else
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral", localizer["errorGeneral"] }
                };

                return new JsonResult(response);
            }
        }

        public async Task<JsonResult> OnPostEdit([FromServices] IServiceProvider serviceProvider,
            [FromServices] IFilesService filesService, [FromServices] IStorageService storageService)
        {
            var validationContext = new ValidationContext(EditProductViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId productsCategoryId = new ObjectId(EditProductViewModel.ProductsCategoryId);

            Expression<Func<StoreProducts, bool>> filter = sp => sp.Id == productsCategoryId;

            StoreProducts storeProducts = await storesProductsRepository.GetOneAsync(filter);

            if (storeProducts == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCategoryNotFound" , localizer["errorCategoryNotFound"].Value }
                };

                return new JsonResult(response);
            }

            ObjectId productId = new ObjectId(EditProductViewModel.Id);

            Product product = storeProducts.Products.FirstOrDefault(p => p.Id == productId);

            if (product == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorProductNotFound" , localizer["errorProductNotFound"].Value }
                };

                return new JsonResult(response);
            }

            product = new Product()
            {
                Id = productId,
                ArabicName = EditProductViewModel.ArabicName,
                EnglishName = EditProductViewModel.EnglishName,
                ArabicDescription = EditProductViewModel.ArabicDescription,
                EnglishDescription = EditProductViewModel.EnglishDescription,
                Calories = EditProductViewModel.Calories,
                Price = EditProductViewModel.Price,
                Discount = new Discount() { DiscountType = EditProductViewModel.DiscountType, Amount = EditProductViewModel.DiscountAmount },
                Addons = product.Addons,
                IsAvailable = EditProductViewModel.IsAvailable,
                Position = EditProductViewModel.Position,
                Image = product.Image
            };

            if (EditProductViewModel.Image != null)
            {
                string fileName = filesService.CreateFileName(productId.ToString(), EditProductViewModel.Image);

                (bool result, string url) imageUploadResult = await storageService.StoreFileAsync(storageService
                    .GetConfiguration().ProductsContainer, fileName, EditProductViewModel.Image, true);

                if (!imageUploadResult.result)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { "errorUploadProductImage" , localizer["errorUploadProductImage"].Value }
                };

                    return new JsonResult(response);
                }

                product.Image = imageUploadResult.url;
            }

            StoreWorkSchedule workSchedule;

            switch (EditProductViewModel.ScheduleType)
            {
                case ScheduleType.OneShift:
                    workSchedule = new StoreWorkSchedule()
                    {
                        ScheduleType = ScheduleType.OneShift,
                        FirstShiftStart = DateTime.SpecifyKind(EditProductViewModel.FirstShiftStart.Value, DateTimeKind.Utc),
                        FirstShiftEnd = DateTime.SpecifyKind(EditProductViewModel.FirstShiftEnd.Value, DateTimeKind.Utc),
                        SecondShiftStart = null,
                        SecondShiftEnd = null,
                    };
                    break;
                case ScheduleType.TwoShifts:
                    workSchedule = new StoreWorkSchedule()
                    {
                        ScheduleType = ScheduleType.TwoShifts,
                        FirstShiftStart = DateTime.SpecifyKind(EditProductViewModel.FirstShiftStart.Value, DateTimeKind.Utc),
                        FirstShiftEnd = DateTime.SpecifyKind(EditProductViewModel.FirstShiftEnd.Value, DateTimeKind.Utc),
                        SecondShiftStart = DateTime.SpecifyKind(EditProductViewModel.SecondShiftStart.Value, DateTimeKind.Utc),
                        SecondShiftEnd = DateTime.SpecifyKind(EditProductViewModel.SecondShiftEnd.Value, DateTimeKind.Utc),
                    };
                    break;
                case ScheduleType.TwentyFourHours:
                    workSchedule = new StoreWorkSchedule()
                    {
                        ScheduleType = ScheduleType.TwentyFourHours,
                        FirstShiftStart = null,
                        FirstShiftEnd = null,
                        SecondShiftStart = null,
                        SecondShiftEnd = null,
                    };
                    break;
                default:
                    workSchedule = null;
                    break;
            }

            product.WorkSchedule = workSchedule;

            filter = sp => sp.Id == productsCategoryId && sp.Products.Any(p => p.Id == productId);

            UpdateDefinition<StoreProducts> update = Builders<StoreProducts>.Update
                .Set(sp => sp.Products[-1], product);

            DatabaseOperationResult operationResult = await storesProductsRepository.UpdateOneAsync(filter, update);

            if (operationResult.Result)
            {
                response.Result = true;

                return new JsonResult(response);
            }
            else
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral", localizer["errorGeneral"] }
                };

                return new JsonResult(response);
            }
        }

        public async Task<IActionResult> OnPostDelete([FromForm] string Id,
            [FromForm] string CategoryId,
            [FromServices] IStorageService storageService)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorProductNotFound"],
                TargetArea = "Admins",
                TargetPage = "Stores/Index"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId storeProductsObjectId = new ObjectId(CategoryId);

            ObjectId productId = new ObjectId(Id);

            FilterDefinition<StoreProducts> filter = Builders<StoreProducts>.Filter
                .Where(sp => sp.Id == storeProductsObjectId);

            StoreProducts storeProducts = await storesProductsRepository.GetOneAsync(filter);

            if (storeProducts == null)
            {
                messageModel.Message = localizer["errorCategoryNotFound"];

                return RedirectToPage("/Message", messageModel);
            }

            Product product = storeProducts.Products.FirstOrDefault(p => p.Id == productId);

            if (product == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            UpdateDefinition<StoreProducts> update = Builders<StoreProducts>.Update
                .PullFilter(sp => sp.Products, p => p.Id == productId);

            DatabaseOperationResult operationResult = await storesProductsRepository.UpdateOneAsync(filter, update);

            if (operationResult.Result)
            {
                string fileName = product.Image.Split("/").Last();

                await storageService.DeleteFileAsync(storageService
                                    .GetConfiguration().ProductsContainer, fileName);

                return RedirectToPage("/Stores/Products", new { area = "Admins", id = CategoryId });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
