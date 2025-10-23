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
    public class ProductAddonChoicesModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<Store> storesRepository;
        private readonly IDatabaseRepository<StoreProducts> storesProductsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "id")]
        public string Id { get; set; } = "";

        [FromQuery(Name = "productId")]
        public string ProductId { get; set; } = "";

        [FromQuery(Name = "categoryId")]
        public string CategoryId { get; set; } = "";

        [BindProperty]
        public AddProductAddonChoiceViewModel AddProductAddonChoiceViewModel { get; set; }

        [BindProperty]
        public EditProductAddonChoiceViewModel EditProductAddonChoiceViewModel { get; set; }

        public Product Product { get; set; }

        public ProductAddon ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public ProductAddonChoicesModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<Store> storesRepository,
            IDatabaseRepository<StoreProducts> storesProductsRepository,
            IStringLocalizer<SharedResource> localizer,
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

            if (string.IsNullOrWhiteSpace(ProductId))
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

            if (string.IsNullOrWhiteSpace(Id))
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorProductAddonNotFound"],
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

            ObjectId productId = new ObjectId(ProductId);

            Product = storeProducts.Products.FirstOrDefault(p => p.Id == productId);

            if (Product == null)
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

            ObjectId productAddOnId = new ObjectId(Id);

            ViewModel = Product.Addons.FirstOrDefault(p => p.Id == productAddOnId);

            if (ViewModel == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorProductAddonNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "Stores/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            if (ViewModel.AddonType != ProductAddonType.SingleMultipleChoice
                && ViewModel.AddonType != ProductAddonType.MultipleChoices)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorNotMultiChoiceAddon"],
                    TargetArea = "Admins",
                    TargetPage = "Stores/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(AddProductAddonChoiceViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId storeProductsId = new ObjectId(AddProductAddonChoiceViewModel.ProductsCategoryId);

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

            ObjectId productId = new ObjectId(AddProductAddonChoiceViewModel.ProductId);

            Product product = storeProducts.Products.FirstOrDefault(p => p.Id == productId);

            if (product == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorProductNotFound" , localizer["errorProductNotFound"].Value }
                };

                return new JsonResult(response);
            }

            ObjectId productAddonId = new ObjectId(AddProductAddonChoiceViewModel.ProductAddonId);

            ProductAddon productAddon = product.Addons.FirstOrDefault(p => p.Id == productAddonId);

            if (productAddon == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorProductNotFound" , localizer["errorProductNotFound"].Value }
                };

                return new JsonResult(response);
            }

            if (productAddon.AddonType != ProductAddonType.SingleMultipleChoice
                && productAddon.AddonType != ProductAddonType.MultipleChoices)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorNotMultiChoiceAddon" , localizer["errorNotMultiChoiceAddon"].Value }
                };

                return new JsonResult(response);
            }

            if (AddProductAddonChoiceViewModel.ActiveByDefault && productAddon.AddonType == ProductAddonType.SingleMultipleChoice)
            {
                bool hasActiveChoice = productAddon.Choices?.Any(c => c.ActiveByDefault) == true;

                if (hasActiveChoice)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { "errorMultiChoiceAddonActiveByDefault" , localizer["errorMultiChoiceAddonActiveByDefault"].Value }
                };

                    return new JsonResult(response);
                }
            }

            ProductAddonChoice addonChoice = new ProductAddonChoice()
            {
                Id = ObjectId.GenerateNewId(),
                ArabicName = AddProductAddonChoiceViewModel.ArabicName,
                EnglishName = AddProductAddonChoiceViewModel.EnglishName,
                IsPaid = AddProductAddonChoiceViewModel.IsPaid,
                Price = AddProductAddonChoiceViewModel.IsPaid ? AddProductAddonChoiceViewModel.Price : 0M,
                ActiveByDefault = AddProductAddonChoiceViewModel.ActiveByDefault
            };

            filter = Builders<StoreProducts>.Filter.Where(sp => sp.Id == storeProductsId);

            UpdateDefinition<StoreProducts> update = Builders<StoreProducts>.Update
                .Push("Products.$[i].Addons.$[j].Choices", addonChoice);

            var arrayFilters = new List<ArrayFilterDefinition> {
                new JsonArrayFilterDefinition<StoreProducts>($"{{'i._id': ObjectId('{productId}')}}"),
                new JsonArrayFilterDefinition<StoreProducts>($"{{'j._id': ObjectId('{productAddonId}')}}")
            };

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

        public async Task<JsonResult> OnPostEdit([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(EditProductAddonChoiceViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId storeProductsId = new ObjectId(EditProductAddonChoiceViewModel.ProductsCategoryId);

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

            ObjectId productId = new ObjectId(EditProductAddonChoiceViewModel.ProductId);

            Product product = storeProducts.Products.FirstOrDefault(p => p.Id == productId);

            if (product == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorProductNotFound" , localizer["errorProductNotFound"].Value }
                };

                return new JsonResult(response);
            }

            ObjectId productAddonId = new ObjectId(EditProductAddonChoiceViewModel.ProductAddonId);

            ProductAddon productAddon = product.Addons.FirstOrDefault(pa => pa.Id == productAddonId);

            if (productAddon == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorProductAddonNotFound" , localizer["errorProductAddonNotFound"].Value }
                };

                return new JsonResult(response);
            }

            if (productAddon.AddonType != ProductAddonType.SingleMultipleChoice
                && productAddon.AddonType != ProductAddonType.MultipleChoices)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorNotMultiChoiceAddon" , localizer["errorNotMultiChoiceAddon"].Value }
                };

                return new JsonResult(response);
            }

            ObjectId productAddonChoiceId = new ObjectId(EditProductAddonChoiceViewModel.Id);

            if (EditProductAddonChoiceViewModel.ActiveByDefault && productAddon.AddonType == ProductAddonType.SingleMultipleChoice)
            {
                bool hasActiveChoice = productAddon.Choices?.Any(c => c.ActiveByDefault && c.Id != productAddonChoiceId) == true;

                if (hasActiveChoice)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { "errorMultiChoiceAddonActiveByDefault" , localizer["errorMultiChoiceAddonActiveByDefault"].Value }
                };

                    return new JsonResult(response);
                }
            }

            ProductAddonChoice productAddonChoice = productAddon.Choices.FirstOrDefault(pa => pa.Id == productAddonChoiceId);

            if (productAddonChoice == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorProductAddonChoiceNotFound" , localizer["errorProductAddonChoiceNotFound"].Value }
                };

                return new JsonResult(response);
            }

            productAddonChoice = new ProductAddonChoice()
            {
                Id = productAddonChoiceId,
                ArabicName = EditProductAddonChoiceViewModel.ArabicName,
                EnglishName = EditProductAddonChoiceViewModel.EnglishName,
                IsPaid = EditProductAddonChoiceViewModel.IsPaid,
                Price = EditProductAddonChoiceViewModel.IsPaid ? EditProductAddonChoiceViewModel.Price : 0M,
                ActiveByDefault = EditProductAddonChoiceViewModel.ActiveByDefault
            };

            filter = new ExpressionFilterDefinition<StoreProducts>(sp => sp.Id == storeProductsId);

            UpdateDefinition<StoreProducts> update = Builders<StoreProducts>.Update
                .Set("Products.$[i].Addons.$[j].Choices.$[k]", productAddonChoice);

            var arrayFilters = new List<ArrayFilterDefinition> {
                new JsonArrayFilterDefinition<StoreProducts>($"{{'i._id': ObjectId('{productId}')}}"),
                new JsonArrayFilterDefinition<StoreProducts>($"{{'j._id': ObjectId('{productAddonId}')}}"),
                new JsonArrayFilterDefinition<StoreProducts>($"{{'k._id': ObjectId('{productAddonChoiceId}')}}")
            };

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
            [FromForm] string ProductId,
            [FromForm] string ProductAddonId)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorProductAddonChoiceNotFound"],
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

            ObjectId productAddonId = new ObjectId(ProductAddonId);

            ProductAddon productAddon = product.Addons.FirstOrDefault(pa => pa.Id == productAddonId);

            if (productAddon == null)
            {
                messageModel.Message = localizer["errorProductAddonNotFound"];

                return RedirectToPage("/Message", messageModel);
            }

            ObjectId productAddonChoiceId = new ObjectId(Id);

            ProductAddonChoice productAddonChoice = productAddon.Choices.FirstOrDefault(pa => pa.Id == productAddonChoiceId);

            if (productAddonChoice == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            filter = new ExpressionFilterDefinition<StoreProducts>(sp => sp.Id == storeProductsObjectId);

            FieldDefinition<StoreProducts> pullFilter = "Products.$[i].Addons.$[j].Choices";

            FilterDefinition<ProductAddonChoice> choiceFilter = new ExpressionFilterDefinition<ProductAddonChoice>(pa => pa.Id == productAddonChoiceId);

            UpdateDefinition<StoreProducts> update = Builders<StoreProducts>.Update
                .PullFilter(pullFilter, choiceFilter);

            var arrayFilters = new List<ArrayFilterDefinition> {
                new JsonArrayFilterDefinition<StoreProducts>($"{{'i._id': ObjectId('{productObjectId}')}}"),
                new JsonArrayFilterDefinition<StoreProducts>($"{{'j._id': ObjectId('{productAddonId}')}}"),
            };

            var updateOptions = new UpdateOptions { ArrayFilters = arrayFilters };

            DatabaseOperationResult operationResult = await storesProductsRepository.UpdateOneAsync(filter, update, updateOptions);

            if (operationResult.Result)
            {
                return RedirectToPage("/Stores/ProductAddonChoices", new { area = "Admins", id = ProductAddonId, productId = ProductId, categoryId = CategoryId });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
