using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Employees;
using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages.Stores
{
    public class ProductsStatusModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<Branch> branchesRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "id")]
        public string Id { get; set; } = "";

        public BranchWithProductsSummary ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public ProductsStatusModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<Branch> branchesRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.branchesRepository = branchesRepository;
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

        public async Task<IActionResult> OnGet([FromServices] IDatabaseRepository<Store> storesRepository)
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorizedInAll(Admin.BranchesPermission, Admin.StoresProductsPermission);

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

            if (!ObjectId.TryParse(Id, out ObjectId branchId))
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorBranchNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "Stores/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            Expression<Func<Branch, bool>> branchesFilter = b => b.Id == branchId;

            Expression<Func<Branch, ObjectId>> branchStoreId = b => b.StoreId;

            Expression<Func<StoreProducts, ObjectId>> storeProductsStoreId = s => s.StoreId;

            Expression<Func<Branch, IEnumerable<StoreProducts>, BranchWithProductsModel>> resultSelector = (b, sp) => new BranchWithProductsModel()
            {
                Id = b.Id,
                StoreId = b.StoreId,
                Address = b.Address,
                BranchProducts = b.BranchProducts,
                StoreProducts = sp
            };

            BranchWithProductsModel branch = await branchesRepository.GetOneGroupJoinedAsync(branchesFilter, branchStoreId, storeProductsStoreId, resultSelector);

            if (branch == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorBranchNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "Stores/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            FilterDefinition<Store> storesFilter = Builders<Store>.Filter.Eq(s => s.Id, branch.StoreId);

            ProjectionDefinition<Store, StoreSummary> projection = Builders<Store>.Projection.As<StoreSummary>();

            StoreSummary store = await storesRepository.GetOneAsAsync(storesFilter, projection);

            if (store == null)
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

            ViewModel = new BranchWithProductsSummary()
            {
                Id = branch.Id,
                StoreId = branch.StoreId,
                Store = store,
                Address = branch.Address,
                Products = branch.StoreProducts.Select(sp =>
                {
                    BranchProducts bp = branch.BranchProducts.FirstOrDefault(bp => bp.Id == sp.Id);

                    return new BranchProductsSummary()
                    {
                        Id = sp.Id,
                        CategoryArabicName = sp.CategoryArabicName,
                        CategoryEnglishName = sp.CategoryEnglishName,
                        Position = sp.Position,
                        Products = sp.Products.Select(storeProduct =>
                        {
                            BranchProduct branchProduct = bp?.Products.FirstOrDefault(branchProduct => branchProduct.Id == storeProduct.Id);

                            return new BranchProductSummary()
                            {
                                Id = storeProduct.Id,
                                ArabicName = storeProduct.ArabicName,
                                EnglishName = storeProduct.EnglishName,
                                Price = storeProduct.Price,
                                Discount = storeProduct.Discount,
                                Position = storeProduct.Position,
                                IsAvailable = branchProduct?.IsAvailable ?? storeProduct.IsAvailable
                            };
                        }).ToList(),
                        IsAvailable = bp?.IsAvailable ?? sp.IsAvailable
                    };
                }).ToList()
            };

            return Page();
        }

        public async Task<JsonResult> OnPost([FromBody] SaveBranchProductsModel Model)
        {
            ApiResponse apiResponse;

            if (!ModelState.IsValid)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new List<string>() { localizer["errorInvalidInput"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId branchId = ObjectId.Parse(Model.BranchId);

            Expression<Func<Branch, bool>> branchFilter = b => b.Id == branchId;

            Expression<Func<Branch, ObjectId>> storeId = b => b.StoreId;

            Expression<Func<StoreProducts, ObjectId>> storeProductsStoreId = sp => sp.StoreId;

            Expression<Func<Branch, IEnumerable<StoreProducts>, BranchWithProductsModel>> resultsSelector = (b, sp) => new BranchWithProductsModel()
            {
                Id = b.Id,
                StoreProducts = sp
            };

            BranchWithProductsModel branch = await branchesRepository.GetOneGroupJoinedAsync(branchFilter, storeId, storeProductsStoreId, resultsSelector);

            if (branch == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.BranchNotFound,
                    Messages = new() { localizer["errorEmployeeBranchNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (branch.StoreProducts == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.StoreProductsNotFound,
                    Messages = new() { localizer["errorStoreProductsNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            List<BranchProducts> branchProducts = Model.BranchProducts.Select(bp => new BranchProducts()
            {
                Id = new ObjectId(bp.Id),
                Products = bp.Products.Select(branchProduct => new BranchProduct()
                {
                    Id = new ObjectId(branchProduct.Id),
                    IsAvailable = branchProduct.IsAvailable
                }).ToList(),
                IsAvailable = bp.IsAvailable
            }).ToList();

            bool invalidBranchProduct = branchProducts.Any(bp => branch.StoreProducts.All(sp => sp.Id != bp.Id)
                || bp.Products.Any(branchProduct => branch.StoreProducts.All(sp => sp.Products.All(storeProduct => storeProduct.Id != branchProduct.Id))));

            if (invalidBranchProduct)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.StoreProductsNotFound,
                    Messages = new() { localizer["errorStoreProductsNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            UpdateDefinition<Branch> branchUpdate = Builders<Branch>.Update
                .Set(b => b.BranchProducts, branchProducts);

            DatabaseOperationResult operationResult = await branchesRepository.UpdateOneAsync(branchFilter, branchUpdate);

            if (operationResult.Result)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };
            }

            return new JsonResult(apiResponse);
        }
    }
}
