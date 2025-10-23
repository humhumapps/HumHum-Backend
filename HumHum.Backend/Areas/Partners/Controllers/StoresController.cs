using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Employees;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Partners.Controllers
{
    [Area("Partners")]
    [Authorize(AuthenticationSchemes = Global.PartnersEmployeesScheme, Policy = Global.PartnerEmployeePolicy, Roles = Global.PartnerEmployeeRole)]
    public class StoresController : Controller
    {
        private readonly IDatabaseRepository<Employee> employeesRepository;
        private readonly IDatabaseRepository<Branch> branchesRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public StoresController(IDatabaseRepository<Employee> employeesRepository, IDatabaseRepository<Branch> branchesRepository,
            IAccountService accountService, IStringLocalizer<SharedResource> localizer)
        {
            this.employeesRepository = employeesRepository;
            this.branchesRepository = branchesRepository;
            this.accountService = accountService;
            this.localizer = localizer;
        }

        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetBranches([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromServices] IDatabaseRepository<Branch> branchesRepository)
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

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Employee, bool>> filter = e => e.Uid == uid;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            Expression<Func<Branch, bool>> branchesFilter = b => b.EmployeeId == employee.Id;

            Expression<Func<Branch, ObjectId>> branchStoreId = b => b.StoreId;

            Expression<Func<Store, ObjectId>> storeId = s => s.Id;

            Expression<Func<Branch, Store, BranchSummary>> branchesResult = (b, s) => new BranchSummary()
            {
                Id = b.Id,
                StoreId = s.Id,
                EmployeeId = b.EmployeeId,
                Address = b.Address,
                IsAvailable = b.IsAvailable,
                Store = new StoreSummary()
                {
                    Id = s.Id,
                    ArabicName = s.ArabicName,
                    EnglishName = s.EnglishName,
                    Image = s.Image
                }
            };

            List<BranchSummary> employeeBranches = await branchesRepository.GetJoinedAsync(branchesFilter, branchStoreId, storeId, branchesResult);

            if (employeeBranches.Count > 0)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    ArrayData = employeeBranches
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.BranchNotFound,
                    Messages = new() { localizer["errorEmployeeBranchNotFound"] }
                };
            }

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> UpdateBranchesAvailability([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] UpdateBranchesAvailabilityModel Model)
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

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Employee, bool>> filter = e => e.Uid == uid;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            List<ObjectId> branchesIds = Model.Branches.Select(b => ObjectId.Parse(b.Id)).ToList();

            FilterDefinition<Branch> branchesFilter = Builders<Branch>.Filter.In(b => b.Id, branchesIds);

            ProjectionDefinition<Branch> projection = Builders<Branch>.Projection
                .Include(b => b.Id)
                .Include(b => b.EmployeeId);

            List<Branch> branches = await branchesRepository.GetManyAsync(branchesFilter, projection);

            bool missingBranch = branchesIds.Any(b => branches.All(br => br.Id != b));

            if (missingBranch)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.BranchNotFound,
                    Messages = new() { localizer["errorBranchNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            bool unAuthorizedAccess = branches.Any(b => b.EmployeeId != employee.Id);

            if (missingBranch)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnAuthorizedOperation,
                    Messages = new() { localizer["errorUnAuthorizedOperation"] }
                };

                return new JsonResult(apiResponse);
            }

            List<UpdateOneModel<Branch>> updates = Model.Branches.Select(b =>
            {
                FilterDefinition<Branch> branchFilter = Builders<Branch>.Filter.Eq(b => b.Id, ObjectId.Parse(b.Id));

                UpdateDefinition<Branch> branchUpdate = Builders<Branch>.Update
                    .Set(b => b.IsAvailable, b.IsAvailable);

                return new UpdateOneModel<Branch>(branchFilter, branchUpdate);
            }).ToList();

            DatabaseOperationResult operationResult = await branchesRepository.BulkUpdatesAsync(updates);

            if (operationResult.Result)
            {
                apiResponse = new ApiResponse()
                {
                    Code = ApiCodes.Success,
                };

                return new JsonResult(apiResponse);
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Data = localizer["errorGeneral"]
                };
            }

            return new JsonResult(apiResponse);
        }

        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetBranchesProducts([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromServices] IDatabaseRepository<Branch> branchesRepository,
            [FromServices] IDatabaseRepository<Store> storesRepository)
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

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Employee, bool>> filter = e => e.Uid == uid;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            Expression<Func<Branch, bool>> branchesFilter = b => b.EmployeeId == employee.Id;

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

            List<BranchWithProductsModel> branches = await branchesRepository.GetGroupJoinedAsync(branchesFilter, branchStoreId, storeProductsStoreId, resultSelector);

            if (branches.Count < 1)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.BranchNotFound,
                    Messages = new() { localizer["errorEmployeeBranchNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            List<ObjectId> storesIds = branches.Select(b => b.StoreId).ToList();

            FilterDefinition<Store> storesFilter = Builders<Store>.Filter.In(s => s.Id, storesIds);

            ProjectionDefinition<Store, StoreSummary> projection = Builders<Store>.Projection.As<StoreSummary>();

            List<StoreSummary> stores = await storesRepository.GetManyAsAsync(storesFilter, projection);

            List<BranchWithProductsSummary> branchesWithProducts = branches.Select(b =>
            {
                return new BranchWithProductsSummary()
                {
                    Id = b.Id,
                    StoreId = b.StoreId,
                    Store = stores.FirstOrDefault(s => s.Id == b.StoreId),
                    Address = b.Address,
                    Products = b.StoreProducts.Select(sp =>
                    {
                        BranchProducts bp = b.BranchProducts.FirstOrDefault(bp => bp.Id == sp.Id);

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
            }).ToList();

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                ArrayData = branchesWithProducts
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> SaveBranchProducts([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] SaveBranchProductsModel Model,
            [FromServices] IDatabaseRepository<Employee> employeesRepository,
            [FromServices] IDatabaseRepository<Branch> branchesRepository)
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

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Employee, bool>> filter = e => e.Uid == uid;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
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
