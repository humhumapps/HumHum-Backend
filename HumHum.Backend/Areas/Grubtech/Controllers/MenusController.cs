using HumHum.Backend.ApiModels.Grubtech;
using HumHum.Backend.ApiModels.Grubtech.Menus;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using Newtonsoft.Json;
using System;
using System.Linq;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Grubtech.Controllers
{
    [Area("Grubtech")]
    [Authorize(AuthenticationSchemes = Global.ApiKeysScheme, Policy = Global.ApiKeysPolicy, Roles = Global.GrubtechApiKeyRole)]
    public class MenusController : Controller
    {
        private readonly IDatabaseRepository<Branch> branchesRepository;
        private readonly IGrubtechBranchesRepository grubtechBranchesRepository;
        private ILogger<MenusController> logger;

        public MenusController(IDatabaseRepository<Branch> branchesRepository,
            IGrubtechBranchesRepository grubtechBranchesRepository,
            ILogger<MenusController> logger)
        {
            this.branchesRepository = branchesRepository;
            this.grubtechBranchesRepository = grubtechBranchesRepository;
            this.logger = logger;
        }

        [HttpPost]
        [ServiceFilter(typeof(LogModelFilter))]
        public async Task<IActionResult> Index([FromBody] GrubtechMenu Model)
        {
            IActionResult result;

            if (!ModelState.IsValid)
            {
                var modelError = ModelState.FirstOrDefault(e => e.Value?.Errors?.Count > 0);

                string fieldName = modelError.Key?.ToLowerInvariant();

                string errorMessage = modelError.Value?.Errors?.FirstOrDefault()?.ErrorMessage;

                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Validation error in request",
                    Code = "VALIDATION_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = errorMessage,
                        Code = "400",
                        Field = fieldName
                    }
                };

                logger.LogWarning("Invalid Grubtech Menu Payload, Model: {0} {1} Response: {2}", JsonConvert.SerializeObject(Model), Environment.NewLine, JsonConvert.SerializeObject(response));

                result = new JsonResult(response)
                {
                    StatusCode = 400
                };

                return result;
            }

            FilterDefinition<Branch> branchFilter = Builders<Branch>.Filter.Eq(b => b.ExternalBranchId, Model.StoreIds?.FirstOrDefault());

            Branch branch = await branchesRepository.GetOneAsync(branchFilter);

            if (branch == null)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Store branch wasn't found",
                    Code = "VALIDATION_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "This store isn't registered on HumHum system",
                        Code = "400",
                        Field = "storeIds"
                    }
                };

                logger.LogWarning("Failed to find Grubtech branch, Model: {0} {1} Response: {2}", JsonConvert.SerializeObject(Model), Environment.NewLine, JsonConvert.SerializeObject(response));

                result = new JsonResult(response)
                {
                    StatusCode = 400
                };

                return result;
            }

            if (Model.IsEmpty())
            {
                DatabaseOperationResult clearMenuOperationResult = await grubtechBranchesRepository.ClearGrubtechMenu(branch.Id, branch.ExternalBranchId, Model.Id);

                if (clearMenuOperationResult.Result)
                {
                    result = new NoContentResult();
                }
                else
                {
                    GrubtechErrorResponse response = new GrubtechErrorResponse()
                    {
                        Message = "Something went wrong",
                        Code = "INTERNAL_SERVER_ERROR",
                        Error = new GrubtechError()
                        {
                            Message = "Something went wrong",
                            Code = "500",
                            Field = "id"
                        }
                    };

                    logger.LogWarning("Failed to clear Grubtech Menu, Model: {0} {1} Response: {2}", JsonConvert.SerializeObject(Model), Environment.NewLine, JsonConvert.SerializeObject(response));

                    result = new JsonResult(response)
                    {
                        StatusCode = 500
                    };
                }

                return result;
            }

            FilterDefinition<GrubtechBranchProducts> branchProductsFilter = Builders<GrubtechBranchProducts>.Filter.Eq(b => b.GrubtechBranchId, branch.ExternalBranchId);

            GrubtechBranchProducts oldBranchProducts = await grubtechBranchesRepository.GetBranchProducts(branchProductsFilter);

            int productIndex = -1;

            GrubtechBranchProducts branchProducts = new GrubtechBranchProducts()
            {
                Id = oldBranchProducts?.Id ?? ObjectId.GenerateNewId(),
                BranchId = branch.Id,
                GrubtechBranchId = branch.ExternalBranchId,
                MenuId = Model.Id,
                ArabicName = Model.Name?.GetLocalizedString("ar", "sa") ?? "",
                EnglishName = Model.Name?.GetLocalizedString("en", "us") ?? "",
                ArabicDescription = Model.Description?.GetLocalizedString("ar", "sa") ?? "",
                EnglishDescription = Model.Description?.GetLocalizedString("en", "us") ?? "",
                ImageUrl = Model.ImageUrl,
                CurrencyCode = Model.CurrencyCode,
                Categories = Model.Categories.Select((category, categoryIndex) =>
                {
                    GrubtechBranchProductCategory oc = oldBranchProducts?.Categories?.FirstOrDefault(oc => oc.CategoryId == category.Id);

                    return new GrubtechBranchProductCategory()
                    {
                        Id = oc?.Id ?? ObjectId.GenerateNewId(),
                        CategoryId = category.Id,
                        ArabicName = category.Name?.GetLocalizedString("ar", "sa") ?? "",
                        EnglishName = category.Name?.GetLocalizedString("en", "us") ?? "",
                        ArabicDescription = category.Description?.GetLocalizedString("ar", "sa") ?? "",
                        EnglishDescription = category.Description?.GetLocalizedString("en", "us") ?? "",
                        WorkSchedule = category.GetWorkSchedule(),
                        Products = Model.Items?.Where(i => i.Type == GrubtechItemType.Item).Join(category.Items, g => g.Id, i => i, (grubtechItem, i) =>
                        {
                            GrubtechBranchProduct op = oc?.Products?.FirstOrDefault(op => op.ItemId == grubtechItem.Id);

                            return new GrubtechBranchProduct()
                            {
                                Id = op?.Id ?? ObjectId.GenerateNewId(),
                                ItemId = grubtechItem.Id,
                                ArabicName = grubtechItem.Name?.GetLocalizedString("ar", "sa") ?? "",
                                EnglishName = grubtechItem.Name?.GetLocalizedString("en", "us") ?? "",
                                ArabicDescription = grubtechItem.Description?.GetLocalizedString("ar", "sa") ?? "",
                                EnglishDescription = grubtechItem.Description?.GetLocalizedString("en", "us") ?? "",
                                ImageUrl = grubtechItem.ImageUrl,
                                Price = grubtechItem.PriceInfo?.Price ?? 0M,
                                Addons = Model.ModifierGroups.Join(grubtechItem.ModifierGroups, g => g.Id, i => i, (grubtechModifierGroup, i) =>
                                {
                                    GrubtechBranchProductAddon oa = op?.Addons?.FirstOrDefault(oa => oa.ModifierGroupId == grubtechModifierGroup.Id);

                                    return new GrubtechBranchProductAddon()
                                    {
                                        Id = oa?.Id ?? ObjectId.GenerateNewId(),
                                        ModifierGroupId = grubtechModifierGroup.Id,
                                        ArabicName = grubtechModifierGroup.Name?.GetLocalizedString("ar", "sa") ?? "",
                                        EnglishName = grubtechModifierGroup.Name?.GetLocalizedString("en", "us") ?? "",
                                        MaxPermitted = grubtechModifierGroup.QuantityInfo?.MaxPermitted ?? 0,
                                        MinPermitted = grubtechModifierGroup.QuantityInfo?.MinPermitted ?? 0,
                                        ProductAddonChoices = Model.Items.Where(i => i.Type == GrubtechItemType.Modifier).Join(grubtechModifierGroup.Modifiers, m => m.Id, i => i, (grubtechModifier, i) => new GrubtechBranchProductAddonChoice()
                                        {
                                            Id = oa?.ProductAddonChoices?.FirstOrDefault(oc => oc.ItemId == grubtechModifier.Id)?.Id ?? ObjectId.GenerateNewId(),
                                            ItemId = grubtechModifier.Id,
                                            ArabicName = grubtechModifier.Name?.GetLocalizedString("ar", "sa") ?? "",
                                            EnglishName = grubtechModifier.Name?.GetLocalizedString("en", "us") ?? "",
                                            ArabicDescription = grubtechModifier.Description?.GetLocalizedString("ar", "sa") ?? "",
                                            EnglishDescription = grubtechModifier.Description?.GetLocalizedString("en", "us") ?? "",
                                            ImageUrl = grubtechModifier.ImageUrl,
                                            Price = grubtechModifier.PriceInfo?.Price ?? 0M,
                                            MaxPermitted = grubtechModifier.QuantityInfo?.MaxPermitted ?? 0,
                                            MinPermitted = grubtechModifier.QuantityInfo?.MinPermitted ?? 0,
                                            Tags = grubtechModifier.Tags,
                                            IsAvailable = grubtechModifier.UnavailableStoreIds?.Contains(branch.ExternalBranchId) != true
                                        }).ToList(),
                                        Tags = grubtechModifierGroup.Tags
                                    };
                                }).ToList(),
                                MaxPermitted = grubtechItem.QuantityInfo?.MaxPermitted ?? 0,
                                MinPermitted = grubtechItem.QuantityInfo?.MinPermitted ?? 0,
                                Tags = grubtechItem.Tags,
                                IsAvailable = grubtechItem.UnavailableStoreIds?.Contains(branch.ExternalBranchId) != true,
                                Position = productIndex++
                            };
                        }).ToList().ToList(),
                        Position = categoryIndex
                    };
                }).ToList(),
            };

            DatabaseOperationResult upsertMenuOperationResult = await grubtechBranchesRepository.InsertOrUpdateGrubtechMenu(branch.Id, branch.ExternalBranchId, branchProducts);

            if (upsertMenuOperationResult.Result)
            {
                result = new NoContentResult();
            }
            else
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Something went wrong",
                    Code = "INTERNAL_SERVER_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Something went wrong",
                        Code = "500",
                        Field = "id"
                    }
                };

                logger.LogWarning("Failed to insert or update Grubtech menu, Model: {0} {1} Response: {2}", JsonConvert.SerializeObject(Model), Environment.NewLine, JsonConvert.SerializeObject(response));

                result = new JsonResult(response)
                {
                    StatusCode = 500
                };
            }

            return result;
        }

        [HttpPost]
        [ServiceFilter(typeof(LogModelFilter))]
        public async Task<IActionResult> ItemsAvailability([FromRoute] string menuId,
            [FromRoute] string itemId,
            [FromBody] GrubtechMenuUpdateAvailability Model)
        {
            IActionResult result;

            if (string.IsNullOrEmpty(menuId))
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Validation error in request",
                    Code = "VALIDATION_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Invalid menu id",
                        Code = "400",
                        Field = "menuId"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 400
                };

                return result;
            }

            if (string.IsNullOrEmpty(itemId))
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Validation error in request",
                    Code = "VALIDATION_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Invalid item id",
                        Code = "400",
                        Field = "itemId"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 400
                };

                return result;
            }

            if (!ModelState.IsValid)
            {
                var modelError = ModelState.FirstOrDefault(e => e.Value?.Errors?.Count > 0);

                string fieldName = modelError.Key?.ToLowerInvariant();

                string errorMessage = modelError.Value?.Errors?.FirstOrDefault()?.ErrorMessage;

                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Validation error in request",
                    Code = "VALIDATION_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = errorMessage,
                        Code = "400",
                        Field = fieldName
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 400
                };

                return result;
            }

            FilterDefinition<Branch> branchFilter = Builders<Branch>.Filter.Eq(b => b.ExternalBranchId, Model.StoreId?.FirstOrDefault());

            Branch branch = await branchesRepository.GetOneAsync(branchFilter);

            if (branch == null)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Store branch wasn't found",
                    Code = "VALIDATION_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "This store isn't registered on HumHum system",
                        Code = "400",
                        Field = "storeId"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 400
                };

                return result;
            }

            FilterDefinition<GrubtechBranchProducts> filter = Builders<GrubtechBranchProducts>.Filter.Eq(gb => gb.MenuId, menuId);

            GrubtechBranchProducts branchProducts = await grubtechBranchesRepository.GetBranchProducts(filter);

            if (branchProducts == null)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Resource not found error",
                    Code = "RESOURCE_NOT_FOUND_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Menu with specified id wasn't found",
                        Code = "404",
                        Field = "menuId"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 404
                };

                return result;
            }

            foreach (GrubtechBranchProductCategory category in branchProducts.Categories)
            {
                foreach (GrubtechBranchProduct product in category.Products)
                {
                    if (product.ItemId == itemId)
                    {
                        product.IsAvailable = Model.Availability == GrubtechItemAvailability.Available;
                    }

                    foreach (GrubtechBranchProductAddon productAddon in product.Addons)
                    {
                        foreach (GrubtechBranchProductAddonChoice productAddonChoice in productAddon.ProductAddonChoices)
                        {
                            if (productAddonChoice.ItemId == itemId)
                            {
                                productAddonChoice.IsAvailable = Model.Availability == GrubtechItemAvailability.Available;
                            }
                        }
                    }
                }
            }

            DatabaseOperationResult upsertMenuOperationResult = await grubtechBranchesRepository.InsertOrUpdateGrubtechMenu(branch.Id, branch.ExternalBranchId, branchProducts);

            if (upsertMenuOperationResult.Result)
            {
                result = new NoContentResult();
            }
            else
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Something went wrong",
                    Code = "INTERNAL_SERVER_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Something went wrong",
                        Code = "500",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 500
                };
            }

            return result;
        }
    }
}
