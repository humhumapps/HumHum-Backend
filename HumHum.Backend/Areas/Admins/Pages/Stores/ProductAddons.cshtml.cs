using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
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
using System.Security.Claims;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages.Stores
{
    public class ProductAddonsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<StoreProducts> storesProductsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "id")]
        public string Id { get; set; } = "";

        [FromQuery(Name = "categoryId")]
        public string CategoryId { get; set; } = "";

        [BindProperty]
        public ShowProductViewModel ShowViewModel { get; set; }

        [BindProperty]
        public AddProductAddonViewModel AddProductAddonViewModel { get; set; }

        [BindProperty]
        public EditProductAddonViewModel EditProductAddonViewModel { get; set; }

        public Product ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public ProductAddonsModel(IDatabaseRepository<Admin> adminsRepository,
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

            if (string.IsNullOrWhiteSpace(CategoryId))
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

            if (string.IsNullOrWhiteSpace(Id))
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorProductNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "Stores/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId storeProductsId = new ObjectId(CategoryId);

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

            ObjectId productId = new ObjectId(Id);

            Product product = storeProducts.Products.FirstOrDefault(p => p.Id == productId);

            if (product == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorProductNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "Stores/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ViewModel = product;

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(AddProductAddonViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId storeProductsId = new ObjectId(AddProductAddonViewModel.ProductsCategoryId);

            FilterDefinition<StoreProducts> filter = Builders<StoreProducts>.Filter.Eq(sp => sp.Id, storeProductsId);

            StoreProducts storeProducts = await storesProductsRepository.GetOneAsync(filter);

            if (storeProducts == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCategoryNotFound" , localizer["errorCategoryNotFound"].Value }
                };

                return new JsonResult(response);
            }

            ObjectId productId = new ObjectId(AddProductAddonViewModel.ProductId);

            Product product = storeProducts.Products.FirstOrDefault(p => p.Id == productId);

            if (product == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorProductNotFound" , localizer["errorProductNotFound"].Value }
                };

                return new JsonResult(response);
            }

            ProductAddon productAddon = new ProductAddon()
            {
                Id = ObjectId.GenerateNewId(),
                ArabicName = AddProductAddonViewModel.ArabicName,
                EnglishName = AddProductAddonViewModel.EnglishName,
                AddonType = AddProductAddonViewModel.AddonType,
                Choices = new List<ProductAddonChoice>(),
                NumericAddonMinimum = AddProductAddonViewModel.NumericAddonMinimum,
                NumericAddonMaximum = AddProductAddonViewModel.NumericAddonMaximum,
                IsRequired = AddProductAddonViewModel.IsRequired,
                IsPaid = AddProductAddonViewModel.IsPaid,
                Price = AddProductAddonViewModel.IsPaid ? AddProductAddonViewModel.Price : 0M,
                ActiveByDefault = AddProductAddonViewModel.ActiveByDefault
            };

            filter = Builders<StoreProducts>.Filter.Where(sp => sp.Id == storeProductsId && sp.Products.Any(p => p.Id == productId));

            UpdateDefinition<StoreProducts> update = Builders<StoreProducts>.Update.Push(sp => sp.Products[-1].Addons, productAddon);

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

        public async Task<JsonResult> OnPostEdit([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(EditProductAddonViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId storeProductsId = new ObjectId(EditProductAddonViewModel.ProductsCategoryId);

            FilterDefinition<StoreProducts> filter = Builders<StoreProducts>.Filter.Eq(sp => sp.Id, storeProductsId);

            StoreProducts storeProducts = await storesProductsRepository.GetOneAsync(filter);

            if (storeProducts == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCategoryNotFound" , localizer["errorCategoryNotFound"].Value }
                };

                return new JsonResult(response);
            }

            ObjectId productId = new ObjectId(EditProductAddonViewModel.ProductId);

            Product product = storeProducts.Products.FirstOrDefault(p => p.Id == productId);

            if (product == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorProductNotFound" , localizer["errorProductNotFound"].Value }
                };

                return new JsonResult(response);
            }

            ObjectId productAddonId = new ObjectId(EditProductAddonViewModel.Id);

            ProductAddon productAddon = product.Addons.FirstOrDefault(pa => pa.Id == productAddonId);

            if (productAddon == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorProductAddonNotFound" , localizer["errorProductAddonNotFound"].Value }
                };

                return new JsonResult(response);
            }

            productAddon = new ProductAddon()
            {
                Id = productAddonId,
                ArabicName = EditProductAddonViewModel.ArabicName,
                EnglishName = EditProductAddonViewModel.EnglishName,
                AddonType = EditProductAddonViewModel.AddonType,
                Choices = productAddon.Choices,
                NumericAddonMinimum = EditProductAddonViewModel.NumericAddonMinimum,
                NumericAddonMaximum = EditProductAddonViewModel.NumericAddonMaximum,
                IsRequired = EditProductAddonViewModel.IsRequired,
                IsPaid = EditProductAddonViewModel.IsPaid,
                Price = EditProductAddonViewModel.IsPaid ? EditProductAddonViewModel.Price : 0M,
                ActiveByDefault = EditProductAddonViewModel.ActiveByDefault
            };

            filter = new ExpressionFilterDefinition<StoreProducts>(sp => sp.Id == storeProductsId);

            UpdateDefinition<StoreProducts> update = Builders<StoreProducts>.Update
                .Set("Products.$[i].Addons.$[j]", productAddon);

            var arrayFilters = new List<ArrayFilterDefinition> { new JsonArrayFilterDefinition<StoreProducts>($"{{'i._id': ObjectId('{productId}')}}"), new JsonArrayFilterDefinition<StoreProducts>($"{{'j._id': ObjectId('{productAddonId}')}}") };
            var updateOptions = new UpdateOptions { ArrayFilters = arrayFilters };

            DatabaseOperationResult operationResult = await storesProductsRepository.UpdateOneAsync(filter, update, updateOptions);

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
            [FromForm] string ProductId)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorProductAddonNotFound"],
                TargetArea = "Admins",
                TargetPage = "Stores/Index"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId storeProductsObjectId = new ObjectId(CategoryId);

            ObjectId productObjectId = new ObjectId(ProductId);

            FilterDefinition<StoreProducts> filter = Builders<StoreProducts>.Filter
                .Where(sp => sp.Id == storeProductsObjectId);

            StoreProducts storeProducts = await storesProductsRepository.GetOneAsync(filter);

            if (storeProducts == null)
            {
                messageModel.Message = localizer["errorCategoryNotFound"];

                return RedirectToPage("/Message", messageModel);
            }

            Product product = storeProducts.Products.FirstOrDefault(p => p.Id == productObjectId);

            if (product == null)
            {
                messageModel.Message = localizer["errorProductNotFound"];

                return RedirectToPage("/Message", messageModel);
            }

            ObjectId productAddonId = new ObjectId(Id);

            ProductAddon productAddon = product.Addons.FirstOrDefault(pa => pa.Id == productAddonId);

            if (productAddon == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            filter = new ExpressionFilterDefinition<StoreProducts>(sp => sp.Id == storeProductsObjectId &&
                sp.Products.Any(p => p.Id == productObjectId));

            UpdateDefinition<StoreProducts> update = Builders<StoreProducts>.Update
                .PullFilter(sp => sp.Products[-1].Addons, pa => pa.Id == productAddonId);

            DatabaseOperationResult operationResult = await storesProductsRepository.UpdateOneAsync(filter, update);

            if (operationResult.Result)
            {
                return RedirectToPage("/Stores/ProductAddons", new { area = "Admins", id = ProductId, categoryId = CategoryId });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
