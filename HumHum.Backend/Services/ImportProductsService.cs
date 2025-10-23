using Ganss.Excel;
using Ganss.Excel.Exceptions;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Stores.Import;
using HumHum.Backend.ViewModels.Admins.Stores.Products;
using HumHum.Backend.ViewModels.Shared;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class ImportProductsService : IImportProductsService
    {
        private readonly MongoDatabaseRepository repository;
        private readonly IServiceProvider serviceProvider;
        private readonly GoogleDriveService googleDriveService;
        private readonly IStorageService storageService;
        private readonly IStringLocalizer<SharedResource> localizer;
        private readonly ILogger<ImportProductsService> logger;

        public ImportProductsService(IOptions<MongoConnectionSettings> options,
            IServiceProvider serviceProvider,
            GoogleDriveService googleDriveService,
            IStorageService storageService,
            IStringLocalizer<SharedResource> localizer,
            ILogger<ImportProductsService> logger)
        {
            this.serviceProvider = serviceProvider;
            this.googleDriveService = googleDriveService;
            this.storageService = storageService;
            this.localizer = localizer;
            this.logger = logger;

            this.repository = new MongoDatabaseRepository(options, logger);
        }

        public async Task<ContentResponse> ImportProductsAsync(ImportProductsViewModel model)
        {
            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync(maxCommitTime: TimeSpan.FromMinutes(10));

                session.StartTransaction();

                (ContentResponse response, List<ProductCategoryViewModel> rows) productsCategories = await loadProductsCategories(model.ProductsCategories);

                if (!productsCategories.response.Result)
                {
                    await session.AbortTransactionAsync();

                    return productsCategories.response;
                }

                ContentResponse response = await saveProductsCategories(session, productsCategories.rows);

                if (!response.Result)
                {
                    await session.AbortTransactionAsync();

                    return response;
                }

                (ContentResponse response, List<ProductViewModel> rows) products = await loadProducts(model.Products);

                if (!products.response.Result)
                {
                    await session.AbortTransactionAsync();

                    return products.response;
                }

                response = await saveProducts(session, products.rows);

                if (!response.Result)
                {
                    await session.AbortTransactionAsync();

                    return response;
                }

                if (model.ProductsAddons != null)
                {
                    (ContentResponse response, List<ProductAddonViewModel> rows) productsAddons = await loadProductsAddons(model.ProductsAddons);

                    if (!productsAddons.response.Result)
                    {
                        await session.AbortTransactionAsync();

                        return productsAddons.response;
                    }

                    response = await saveProductsAddons(session, productsAddons.rows);

                    if (!response.Result)
                    {
                        await session.AbortTransactionAsync();

                        return response;
                    }
                }

                if (model.ProductsAddonsChoices != null)
                {
                    (ContentResponse response, List<ProductAddonChoiceViewModel> rows) productsAddonsChoices = await loadProductsAddonsChoices(model.ProductsAddonsChoices);

                    if (!productsAddonsChoices.response.Result)
                    {
                        await session.AbortTransactionAsync();

                        return products.response;
                    }

                    response = await saveProductsAddonsChoices(session, productsAddonsChoices.rows);

                    if (!response.Result)
                    {
                        await session.AbortTransactionAsync();

                        return response;
                    }
                }

                await session.CommitTransactionAsync();

                response = new ContentResponse()
                {
                    Result = true
                };

                return response;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ImportProductsService, ex, "Failed to import products");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.ImportProductsService, abortException, "Failed to abort transaction session");
                }
            }
            finally
            {
                try
                {
                    session?.Dispose();
                }
                catch (Exception disposeException)
                {
                    logger.LogWarning(LoggingEvents.ImportProductsService, disposeException, "Failed to dispose transaction session");
                }
            }

            ContentResponse result = new ContentResponse()
            {
                Result = false,
                Errors = new Dictionary<string, string>
                {
                    { nameof(ImportProductsViewModel.ProductsCategories), localizer["errorGeneral"] }
                }
            };

            return result;
        }

        private async Task<(ContentResponse response, List<ProductCategoryViewModel> rows)> loadProductsCategories(IFormFile file)
        {
            ContentResponse response = new ContentResponse();

            try
            {
                ExcelMapper excelFile = new ExcelMapper();

                excelFile.AddMapping<ProductCategoryViewModel>(1, pc => pc.Id);
                excelFile.AddMapping<ProductCategoryViewModel>(2, pc => pc.StoreId);
                excelFile.AddMapping<ProductCategoryViewModel>(3, pc => pc.ArabicName);
                excelFile.AddMapping<ProductCategoryViewModel>(4, pc => pc.EnglishName);
                excelFile.AddMapping<ProductCategoryViewModel>(5, pc => pc.Position);

                IEnumerable<ProductCategoryViewModel> rows = await excelFile.FetchAsync<ProductCategoryViewModel>(file.OpenReadStream());

                response.Result = true;

                return new(response, rows.ToList());
            }
            catch (ExcelMapperConvertException ex)
            {
                string errorMessage = string.Format(localizer["errorImportConversionException"], ex.Line, ex.Column);

                response = new ContentResponse()
                {
                    Result = false,
                    Errors = new Dictionary<string, string>
                    {
                        { nameof(ImportProductsViewModel.ProductsCategories), errorMessage }
                    }
                };

                return (response, null);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ImportProductsService, ex, "Failed to load products categories files");
            }

            response = new ContentResponse()
            {
                Result = false,
                Errors = new Dictionary<string, string>
                {
                    { nameof(ImportProductsViewModel.ProductsCategories), localizer["errorGeneral"] }
                }
            };

            return (response, null);
        }

        private async Task<(ContentResponse response, List<ProductViewModel> products)> loadProducts(IFormFile file)
        {
            ContentResponse response = new ContentResponse();

            try
            {
                ExcelMapper excelFile = new ExcelMapper();

                excelFile.AddMapping<ProductViewModel>(1, pc => pc.Id);
                excelFile.AddMapping<ProductViewModel>(2, pc => pc.ProductsCategoryId);
                excelFile.AddMapping<ProductViewModel>(3, pc => pc.ArabicName);
                excelFile.AddMapping<ProductViewModel>(4, pc => pc.EnglishName);
                excelFile.AddMapping<ProductViewModel>(5, pc => pc.ArabicDescription);
                excelFile.AddMapping<ProductViewModel>(6, pc => pc.EnglishDescription);
                excelFile.AddMapping<ProductViewModel>(7, pc => pc.Price);

                excelFile
                    .AddMapping<ProductViewModel>(8, pc => pc.IsAvailable)
                    .SetPropertyUsing(v => (v as string) == "Available");

                excelFile.AddMapping<ProductViewModel>(9, pc => pc.Position);

                excelFile.AddMapping<ProductViewModel>(10, pc => pc.ImageUrl);

                excelFile.AddMapping<ProductViewModel>(11, pc => pc.Calories);

                excelFile
                    .AddMapping<ProductViewModel>(12, pc => pc.DiscountType)
                    .SetPropertyUsing(v =>
                    {
                        string value = v as string;

                        DiscountType? discountType;

                        switch (value)
                        {
                            case "Fixed Amount":
                                discountType = DiscountType.Value;
                                break;
                            case "Percentage":
                                discountType = DiscountType.Percentage;
                                break;
                            default:
                                discountType = DiscountType.NoDiscount;
                                break;
                        }

                        return discountType;
                    });

                excelFile.AddMapping<ProductViewModel>(13, pc => pc.DiscountAmount);

                excelFile
                    .AddMapping<ProductViewModel>(14, pc => pc.ScheduleType)
                    .SetPropertyUsing(v =>
                    {
                        string value = v as string;

                        ScheduleType? scheduleType;

                        switch (value)
                        {
                            case "24 Hr":
                                scheduleType = ScheduleType.TwentyFourHours;
                                break;
                            case "One Shift":
                                scheduleType = ScheduleType.OneShift;
                                break;
                            case "Two Shifts":
                                scheduleType = ScheduleType.TwoShifts;
                                break;
                            default:
                                scheduleType = null;
                                break;
                        }

                        return scheduleType;
                    });

                excelFile
                    .AddMapping<ProductViewModel>(15, pc => pc.FirstShiftStart)
                    .SetPropertyUsing(v =>
                    {
                        string value = v as string;

                        bool result = DateTime.TryParseExact(value, Const.Formats.Time, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dateTime);

                        if (result)
                        {
                            return dateTime;
                        }
                        else
                        {
                            return null;
                        }
                    });

                excelFile
                    .AddMapping<ProductViewModel>(16, pc => pc.FirstShiftEnd)
                    .SetPropertyUsing(v =>
                    {
                        string value = v as string;

                        bool result = DateTime.TryParseExact(value, Const.Formats.Time, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dateTime);

                        if (result)
                        {
                            return dateTime;
                        }
                        else
                        {
                            return null;
                        }
                    });

                excelFile
                    .AddMapping<ProductViewModel>(17, pc => pc.SecondShiftStart)
                    .SetPropertyUsing(v =>
                    {
                        string value = v as string;

                        bool result = DateTime.TryParseExact(value, Const.Formats.Time, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dateTime);

                        if (result)
                        {
                            return dateTime;
                        }
                        else
                        {
                            return null;
                        }
                    });

                excelFile
                    .AddMapping<ProductViewModel>(18, pc => pc.SecondShiftEnd)
                    .SetPropertyUsing(v =>
                    {
                        string value = v as string;

                        bool result = DateTime.TryParseExact(value, Const.Formats.Time, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dateTime);

                        if (result)
                        {
                            return dateTime;
                        }
                        else
                        {
                            return null;
                        }
                    });

                IEnumerable<ProductViewModel> rows = await excelFile.FetchAsync<ProductViewModel>(file.OpenReadStream());

                response.Result = true;

                return new(response, rows.ToList());
            }
            catch (ExcelMapperConvertException ex)
            {
                string errorMessage = string.Format(localizer["errorImportConversionException"], ex.Line, ex.Column);

                response = new ContentResponse()
                {
                    Result = false,
                    Errors = new Dictionary<string, string>
                    {
                        { nameof(ImportProductsViewModel.Products), errorMessage }
                    }
                };

                return (response, null);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ImportProductsService, ex, "Failed to load products files");
            }

            response = new ContentResponse()
            {
                Result = false,
                Errors = new Dictionary<string, string>
                {
                    { nameof(ImportProductsViewModel.Products), localizer["errorGeneral"] }
                }
            };

            return (response, null);
        }

        private async Task<(ContentResponse response, List<ProductAddonViewModel> rows)> loadProductsAddons(IFormFile file)
        {
            ContentResponse response = new ContentResponse();

            try
            {
                ExcelMapper excelFile = new ExcelMapper();

                excelFile.AddMapping<ProductAddonViewModel>(1, pc => pc.Id);
                excelFile.AddMapping<ProductAddonViewModel>(2, pc => pc.ProductsCategoryId);
                excelFile.AddMapping<ProductAddonViewModel>(3, pc => pc.ProductId);
                excelFile.AddMapping<ProductAddonViewModel>(4, pc => pc.ArabicName);
                excelFile.AddMapping<ProductAddonViewModel>(5, pc => pc.EnglishName);

                excelFile
                    .AddMapping<ProductAddonViewModel>(6, pc => pc.IsRequired)
                    .SetPropertyUsing(v => (v as string) == "Required");

                excelFile
                    .AddMapping<ProductAddonViewModel>(7, pc => pc.IsPaid)
                    .SetPropertyUsing(v => (v as string) == "Paid");

                excelFile.AddMapping<ProductAddonViewModel>(8, pc => pc.Price);

                excelFile
                    .AddMapping<ProductAddonViewModel>(9, pc => pc.AddonType)
                    .SetPropertyUsing(v =>
                    {
                        string value = v as string;

                        ProductAddonType addonType;

                        switch (value)
                        {
                            case "Single Choice":
                                addonType = ProductAddonType.SingleChoice;
                                break;
                            case "Single Multiple Choice":
                                addonType = ProductAddonType.SingleMultipleChoice;
                                break;
                            case "Multiple Choices":
                                addonType = ProductAddonType.MultipleChoices;
                                break;
                            case "Numeric":
                                addonType = ProductAddonType.Numeric;
                                break;
                            default:
                                throw new InvalidEnumArgumentException("Invalid product addon type");
                        }

                        return addonType;
                    });

                IEnumerable<ProductAddonViewModel> rows = await excelFile.FetchAsync<ProductAddonViewModel>(file.OpenReadStream());

                response.Result = true;

                return new(response, rows.ToList());
            }
            catch (ExcelMapperConvertException ex)
            {
                string errorMessage = string.Format(localizer["errorImportConversionException"], ex.Line, ex.Column);

                response = new ContentResponse()
                {
                    Result = false,
                    Errors = new Dictionary<string, string>
                    {
                        { nameof(ImportProductsViewModel.ProductsAddons), errorMessage }
                    }
                };

                return (response, null);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ImportProductsService, ex, "Failed to load products addons files");
            }

            response = new ContentResponse()
            {
                Result = false,
                Errors = new Dictionary<string, string>
                {
                    { nameof(ImportProductsViewModel.ProductsAddons), localizer["errorGeneral"] }
                }
            };

            return (response, null);
        }

        private async Task<(ContentResponse response, List<ProductAddonChoiceViewModel> rows)> loadProductsAddonsChoices(IFormFile file)
        {
            ContentResponse response = new ContentResponse();

            try
            {
                ExcelMapper excelFile = new ExcelMapper();

                excelFile.AddMapping<ProductAddonChoiceViewModel>(1, pc => pc.Id);
                excelFile.AddMapping<ProductAddonChoiceViewModel>(2, pc => pc.ProductsCategoryId);
                excelFile.AddMapping<ProductAddonChoiceViewModel>(3, pc => pc.ProductId);
                excelFile.AddMapping<ProductAddonChoiceViewModel>(4, pc => pc.ProductAddonId);
                excelFile.AddMapping<ProductAddonChoiceViewModel>(5, pc => pc.ArabicName);
                excelFile.AddMapping<ProductAddonChoiceViewModel>(6, pc => pc.EnglishName);

                excelFile
                    .AddMapping<ProductAddonChoiceViewModel>(7, pc => pc.IsPaid)
                    .SetPropertyUsing(v => (v as string) == "Paid");

                excelFile.AddMapping<ProductAddonChoiceViewModel>(8, pc => pc.Price);

                excelFile
                    .AddMapping<ProductAddonChoiceViewModel>(9, pc => pc.ActiveByDefault)
                    .SetPropertyUsing(v => (v as string) == "Active");

                IEnumerable<ProductAddonChoiceViewModel> rows = await excelFile.FetchAsync<ProductAddonChoiceViewModel>(file.OpenReadStream());

                response.Result = true;

                return new(response, rows.ToList());
            }
            catch (ExcelMapperConvertException ex)
            {
                string errorMessage = string.Format(localizer["errorImportConversionException"], ex.Line, ex.Column);

                response = new ContentResponse()
                {
                    Result = false,
                    Errors = new Dictionary<string, string>
                    {
                        { nameof(ImportProductsViewModel.ProductsAddonsChoices), errorMessage }
                    }
                };

                return (response, null);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ImportProductsService, ex, "Failed to load products addons choices files");
            }

            response = new ContentResponse()
            {
                Result = false,
                Errors = new Dictionary<string, string>
                {
                    { nameof(ImportProductsViewModel.ProductsAddonsChoices), localizer["errorGeneral"] }
                }
            };

            return (response, null);
        }

        private async Task<ContentResponse> saveProductsCategories(IClientSessionHandle session, List<ProductCategoryViewModel> productsCategories)
        {
            List<ObjectId> storesIds = new List<ObjectId>();

            List<WriteModel<StoreProducts>> productsCategoriesWrites = new List<WriteModel<StoreProducts>>();

            for (int i = 0; i < productsCategories.Count; i++)
            {
                ProductCategoryViewModel categoryViewModel = productsCategories[i];

                var validationContext = new ValidationContext(categoryViewModel, serviceProvider, null);

                LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

                if (!validationResult.Result)
                {
                    string errorMessage = string.Format(localizer["errorImportProductsCategories"], i + 1, validationResult.Errors.FirstOrDefault().Value);

                    ContentResponse response = new ContentResponse()
                    {
                        Result = false,
                        Errors = new Dictionary<string, string>
                            {
                                { nameof(ImportProductsViewModel.ProductsCategories), errorMessage }
                            }
                    };

                    return response;
                }

                ObjectId storeId = new ObjectId(categoryViewModel.StoreId);

                storesIds.Add(storeId);

                StoreProducts storeCategory = new StoreProducts()
                {
                    Id = new ObjectId(categoryViewModel.Id),
                    StoreId = storeId,
                    CategoryArabicName = categoryViewModel.ArabicName,
                    CategoryEnglishName = categoryViewModel.EnglishName,
                    Products = new List<Product>(),
                    Position = categoryViewModel.Position,
                };

                InsertOneModel<StoreProducts> insertOneModel = new InsertOneModel<StoreProducts>(storeCategory);
                productsCategoriesWrites.Add(insertOneModel);
            }

            FilterDefinition<Store> storesFilter = Builders<Store>.Filter.In(s => s.Id, storesIds);

            ProjectionDefinition<Store, ObjectIdViewModel> storesProjection = Builders<Store>.Projection.As<ObjectIdViewModel>();

            List<ObjectIdViewModel> inDatabaseStores = await repository.Stores.Find(session, storesFilter).Project(storesProjection).ToListAsync();

            if (inDatabaseStores.Count < storesIds.Count)
            {
                (int index, ObjectId element)? invalidStoreId = storesIds.FirstOrDefaultWithIndex(s => inDatabaseStores.All(dbId => dbId.Id != s));

                if (invalidStoreId != null)
                {
                    string storeNotFoundMessage = $"{localizer["errorStoreNotFound"]} {invalidStoreId.Value.element}";

                    string errorMessage = string.Format(localizer["errorImportProductsCategories"], invalidStoreId.Value.index + 1, storeNotFoundMessage);

                    ContentResponse response = new ContentResponse()
                    {
                        Result = false,
                        Errors = new Dictionary<string, string>
                            {
                                { nameof(ImportProductsViewModel.ProductsCategories), errorMessage }
                            }
                    };
                }
            }

            if (productsCategoriesWrites.Count > 0)
            {
                BulkWriteResult<StoreProducts> writeProductsCategoriesResult = await repository.StoresProducts.BulkWriteAsync(session, productsCategoriesWrites);
            }

            return new ContentResponse()
            {
                Result = true
            };
        }

        private async Task<ContentResponse> saveProducts(IClientSessionHandle session, List<ProductViewModel> products)
        {
            List<ObjectId> productsCtageoriesIds = new List<ObjectId>();

            List<WriteModel<StoreProducts>> productsWrites = new List<WriteModel<StoreProducts>>();

            for (int i = 0; i < products.Count; i++)
            {
                ProductViewModel productViewModel = products[i];

                var validationContext = new ValidationContext(productViewModel, serviceProvider, null);

                LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

                if (!validationResult.Result)
                {
                    string errorMessage = string.Format(localizer["errorImportProducts"], i + 1, validationResult.Errors.FirstOrDefault().Value);

                    ContentResponse response = new ContentResponse()
                    {
                        Result = false,
                        Errors = new Dictionary<string, string>
                            {
                                { nameof(ImportProductsViewModel.Products), errorMessage }
                            }
                    };

                    return response;
                }

                ObjectId productId = new ObjectId(productViewModel.Id);

                using Stream stream = await googleDriveService.DriveDownloadFile(productViewModel.ImageUrl);

                (bool result, string url) imageUploadResult = stream != null ? await storageService.StoreImageAsync(storageService
                    .GetConfiguration().ProductsContainer, productViewModel.Id, stream, true) : (false, null);

                if (!imageUploadResult.result)
                {
                    string importImageError = string.Format(localizer["errorImportProductImage"], productViewModel.Id);

                    string errorMessage = string.Format(localizer["errorImportProducts"], i + 1, importImageError);

                    ContentResponse response = new ContentResponse()
                    {
                        Result = false,
                        Errors = new Dictionary<string, string>
                            {
                                { nameof(ImportProductsViewModel.Products), errorMessage }
                            }
                    };

                    return response;
                }

                ObjectId productsCategoryId = new ObjectId(productViewModel.ProductsCategoryId);

                productsCtageoriesIds.Add(productsCategoryId);

                Product product = new Product()
                {
                    Id = new ObjectId(productViewModel.Id),
                    ArabicName = productViewModel.ArabicName,
                    EnglishName = productViewModel.EnglishName,
                    ArabicDescription = productViewModel.ArabicDescription,
                    EnglishDescription = productViewModel.EnglishDescription,
                    Calories = productViewModel.Calories,
                    Price = productViewModel.Price,
                    Discount = new Discount() { DiscountType = productViewModel.DiscountType, Amount = productViewModel.DiscountAmount },
                    Addons = new List<ProductAddon>(),
                    IsAvailable = productViewModel.IsAvailable,
                    Position = productViewModel.Position,
                    Image = imageUploadResult.url
                };

                StoreWorkSchedule workSchedule;

                switch (productViewModel.ScheduleType)
                {
                    case ScheduleType.OneShift:
                        workSchedule = new StoreWorkSchedule()
                        {
                            ScheduleType = ScheduleType.OneShift,
                            FirstShiftStart = DateTime.SpecifyKind(productViewModel.FirstShiftStart.Value, DateTimeKind.Utc),
                            FirstShiftEnd = DateTime.SpecifyKind(productViewModel.FirstShiftEnd.Value, DateTimeKind.Utc),
                            SecondShiftStart = null,
                            SecondShiftEnd = null,
                        };
                        break;
                    case ScheduleType.TwoShifts:
                        workSchedule = new StoreWorkSchedule()
                        {
                            ScheduleType = ScheduleType.TwoShifts,
                            FirstShiftStart = DateTime.SpecifyKind(productViewModel.FirstShiftStart.Value, DateTimeKind.Utc),
                            FirstShiftEnd = DateTime.SpecifyKind(productViewModel.FirstShiftEnd.Value, DateTimeKind.Utc),
                            SecondShiftStart = DateTime.SpecifyKind(productViewModel.SecondShiftStart.Value, DateTimeKind.Utc),
                            SecondShiftEnd = DateTime.SpecifyKind(productViewModel.SecondShiftEnd.Value, DateTimeKind.Utc),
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

                FilterDefinition<StoreProducts> filter = Builders<StoreProducts>.Filter.Eq(s => s.Id, productsCategoryId);

                UpdateDefinition<StoreProducts> update = Builders<StoreProducts>.Update.Push(sp => sp.Products, product);

                UpdateOneModel<StoreProducts> updateProductsModel = new UpdateOneModel<StoreProducts>(filter, update);

                productsWrites.Add(updateProductsModel);
            }

            FilterDefinition<StoreProducts> storesProductsFilter = Builders<StoreProducts>.Filter.In(sp => sp.Id, productsCtageoriesIds);

            ProjectionDefinition<StoreProducts, ObjectIdViewModel> storesProductsProjection = Builders<StoreProducts>.Projection.As<ObjectIdViewModel>();

            List<ObjectIdViewModel> inDatabaseStores = await repository.StoresProducts.Find(session, storesProductsFilter).Project(storesProductsProjection).ToListAsync();

            if (inDatabaseStores.Count < productsCtageoriesIds.Count)
            {
                (int index, ObjectId element)? invalidProductCategoryId = productsCtageoriesIds.FirstOrDefaultWithIndex(s => inDatabaseStores.All(dbId => dbId.Id != s));

                if (invalidProductCategoryId != null)
                {
                    string storeNotFoundMessage = $"{localizer["errorCategoryNotFound"]} {invalidProductCategoryId.Value.element}";

                    string errorMessage = string.Format(localizer["errorImportProducts"], invalidProductCategoryId.Value.index + 1, storeNotFoundMessage);

                    ContentResponse response = new ContentResponse()
                    {
                        Result = false,
                        Errors = new Dictionary<string, string>
                            {
                                { nameof(ImportProductsViewModel.Products), errorMessage }
                            }
                    };
                }
            }

            if (productsWrites.Count > 0)
            {
                BulkWriteResult<StoreProducts> writeProductsResult = await repository.StoresProducts.BulkWriteAsync(session, productsWrites);
            }

            return new ContentResponse()
            {
                Result = true
            };
        }

        private async Task<ContentResponse> saveProductsAddons(IClientSessionHandle session, List<ProductAddonViewModel> productsAddons)
        {
            List<ObjectId> productsCategoriesIds = productsAddons.Select(pa => new ObjectId(pa.ProductsCategoryId)).ToList();

            FilterDefinition<StoreProducts> storesProductsFilter = Builders<StoreProducts>.Filter.In(sp => sp.Id, productsCategoriesIds);

            ProjectionDefinition<StoreProducts, StoreProductsSummary> storesProductsProjection = Builders<StoreProducts>.Projection.As<StoreProductsSummary>();

            List<StoreProductsSummary> inDatabaseProductsCategories = await repository.StoresProducts.Find(session, storesProductsFilter).Project(storesProductsProjection).ToListAsync();

            if (inDatabaseProductsCategories.Count < productsCategoriesIds.Count)
            {
                (int index, ObjectId element)? invalidCategoryId = productsCategoriesIds.FirstOrDefaultWithIndex(s => inDatabaseProductsCategories.All(dbId => dbId.Id != s));

                if (invalidCategoryId != null)
                {
                    string storeNotFoundMessage = $"{localizer["errorCategoryNotFound"]} {invalidCategoryId.Value.element}";

                    string errorMessage = string.Format(localizer["errorImportProductsAddons"], invalidCategoryId.Value.index + 1, storeNotFoundMessage);

                    ContentResponse response = new ContentResponse()
                    {
                        Result = false,
                        Errors = new Dictionary<string, string>
                            {
                                { nameof(ImportProductsViewModel.ProductsAddons), errorMessage }
                            }
                    };
                }
            }

            List<WriteModel<StoreProducts>> productsWrites = new List<WriteModel<StoreProducts>>();

            for (int i = 0; i < productsAddons.Count; i++)
            {
                ProductAddonViewModel productAddonViewModel = productsAddons[i];

                var validationContext = new ValidationContext(productAddonViewModel, serviceProvider, null);

                LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

                if (!validationResult.Result)
                {
                    string errorMessage = string.Format(localizer["errorImportProductsAddons"], i + 1, validationResult.Errors.FirstOrDefault().Value);

                    ContentResponse response = new ContentResponse()
                    {
                        Result = false,
                        Errors = new Dictionary<string, string>
                        {
                            { nameof(ImportProductsViewModel.ProductsAddons), errorMessage }
                        }
                    };

                    return response;
                }

                ObjectId categoryId = new ObjectId(productAddonViewModel.ProductsCategoryId);

                ObjectId productId = new ObjectId(productAddonViewModel.ProductId);

                ProductSummary product = inDatabaseProductsCategories.FirstOrDefault(pc => pc.Id == categoryId)?.Products.FirstOrDefault(p => p.Id == productId);

                if (product == null)
                {
                    string productNotFoundMessage = $"{localizer["errorProductNotFound"]} {productId}";

                    string errorMessage = string.Format(localizer["errorImportProductsAddons"], i + 1, productNotFoundMessage);

                    ContentResponse response = new ContentResponse()
                    {
                        Result = false,
                        Errors = new Dictionary<string, string>
                            {
                                { nameof(ImportProductsViewModel.ProductsAddons), errorMessage }
                            }
                    };

                    return response;
                }

                ProductAddon productAddon = new ProductAddon()
                {
                    Id = new ObjectId(productAddonViewModel.Id),
                    ArabicName = productAddonViewModel.ArabicName,
                    EnglishName = productAddonViewModel.EnglishName,
                    AddonType = productAddonViewModel.AddonType,
                    Choices = new List<ProductAddonChoice>(),
                    NumericAddonMinimum = productAddonViewModel.NumericAddonMinimum,
                    NumericAddonMaximum = productAddonViewModel.NumericAddonMaximum,
                    IsRequired = productAddonViewModel.IsRequired,
                    IsPaid = productAddonViewModel.IsPaid,
                    Price = productAddonViewModel.IsPaid ? productAddonViewModel.Price : 0M,
                    ActiveByDefault = productAddonViewModel.ActiveByDefault
                };

                FilterDefinition<StoreProducts> filter = Builders<StoreProducts>.Filter.Where(sp => sp.Id == categoryId && sp.Products.Any(p => p.Id == productId));

                UpdateDefinition<StoreProducts> update = Builders<StoreProducts>.Update.Push(sp => sp.Products[-1].Addons, productAddon);

                UpdateOneModel<StoreProducts> updateProductAddonsModel = new UpdateOneModel<StoreProducts>(filter, update);

                productsWrites.Add(updateProductAddonsModel);
            }

            if (productsWrites.Count > 0)
            {
                BulkWriteResult<StoreProducts> writeProductsResult = await repository.StoresProducts.BulkWriteAsync(session, productsWrites);
            }

            return new ContentResponse()
            {
                Result = true
            };
        }

        private async Task<ContentResponse> saveProductsAddonsChoices(IClientSessionHandle session, List<ProductAddonChoiceViewModel> productsAddonsChoices)
        {
            List<ObjectId> productsCategoriesIds = productsAddonsChoices.Select(pa => new ObjectId(pa.ProductsCategoryId)).ToList();

            List<IGrouping<string, ProductAddonChoiceViewModel>> groupedChoices = productsAddonsChoices.GroupBy(ac => ac.ProductAddonId).ToList();

            FilterDefinition<StoreProducts> storesProductsFilter = Builders<StoreProducts>.Filter.In(sp => sp.Id, productsCategoriesIds);

            ProjectionDefinition<StoreProducts, StoreProductsSummary> storesProductsProjection = Builders<StoreProducts>.Projection.As<StoreProductsSummary>();

            List<StoreProductsSummary> inDatabaseProductsCategories = await repository.StoresProducts.Find(session, storesProductsFilter).Project(storesProductsProjection).ToListAsync();

            if (inDatabaseProductsCategories.Count < productsCategoriesIds.Count)
            {
                (int index, ObjectId element)? invalidCategoryId = productsCategoriesIds.FirstOrDefaultWithIndex(s => inDatabaseProductsCategories.All(dbId => dbId.Id != s));

                if (invalidCategoryId != null)
                {
                    string storeNotFoundMessage = $"{localizer["errorCategoryNotFound"]} {invalidCategoryId.Value.element}";

                    string errorMessage = string.Format(localizer["errorImportProductsAddonsChoices"], invalidCategoryId.Value.index + 1, storeNotFoundMessage);

                    ContentResponse response = new ContentResponse()
                    {
                        Result = false,
                        Errors = new Dictionary<string, string>
                            {
                                { nameof(ImportProductsViewModel.ProductsAddons), errorMessage }
                            }
                    };
                }
            }

            List<WriteModel<StoreProducts>> productsWrites = new List<WriteModel<StoreProducts>>();

            for (int i = 0; i < productsAddonsChoices.Count; i++)
            {
                ProductAddonChoiceViewModel productAddonChoiceViewModel = productsAddonsChoices[i];

                var validationContext = new ValidationContext(productAddonChoiceViewModel, serviceProvider, null);

                LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

                if (!validationResult.Result)
                {
                    string errorMessage = string.Format(localizer["errorImportProductsAddonsChoices"], i + 1, validationResult.Errors.FirstOrDefault().Value);

                    ContentResponse response = new ContentResponse()
                    {
                        Result = false,
                        Errors = new Dictionary<string, string>
                            {
                                { nameof(ImportProductsViewModel.ProductsAddons), errorMessage }
                            }
                    };

                    return response;
                }

                ObjectId categoryId = new ObjectId(productAddonChoiceViewModel.ProductsCategoryId);

                ObjectId productId = new ObjectId(productAddonChoiceViewModel.ProductId);

                ProductSummary product = inDatabaseProductsCategories.FirstOrDefault(pc => pc.Id == categoryId)?.Products.FirstOrDefault(p => p.Id == productId);

                if (product == null)
                {
                    string productNotFoundMessage = $"{localizer["errorProductNotFound"]} {productId}";

                    string errorMessage = string.Format(localizer["errorImportProductsAddonsChoices"], i + 1, productNotFoundMessage);

                    ContentResponse response = new ContentResponse()
                    {
                        Result = false,
                        Errors = new Dictionary<string, string>
                            {
                                { nameof(ImportProductsViewModel.ProductsAddonsChoices), errorMessage }
                            }
                    };

                    return response;
                }

                ObjectId productAddonId = new ObjectId(productAddonChoiceViewModel.ProductAddonId);

                ProductAddonSummary productAddon = product.Addons.FirstOrDefault(pa => pa.Id == productAddonId);

                if (productAddon == null)
                {
                    string productAddonNotFoundMessage = $"{localizer["errorProductAddonNotFound"]} {productAddonId}";

                    string errorMessage = string.Format(localizer["errorImportProductsAddonsChoices"], i + 1, productAddonNotFoundMessage);

                    ContentResponse response = new ContentResponse()
                    {
                        Result = false,
                        Errors = new Dictionary<string, string>
                            {
                                { nameof(ImportProductsViewModel.ProductsAddonsChoices), errorMessage }
                            }
                    };

                    return response;
                }

                if (productAddon.AddonType != ProductAddonType.SingleMultipleChoice
                    && productAddon.AddonType != ProductAddonType.MultipleChoices)
                {
                    string productAddonNotMultiChoiceAddon = localizer["errorNotMultiChoiceAddon"];

                    string errorMessage = string.Format(localizer["errorImportProductsAddonsChoices"], i + 1, productAddonNotMultiChoiceAddon);

                    ContentResponse response = new ContentResponse()
                    {
                        Result = false,
                        Errors = new Dictionary<string, string>
                        {
                            { nameof(ImportProductsViewModel.ProductsAddonsChoices), errorMessage }
                        }
                    };

                    return response;
                }

                ObjectId productAddonChoiceId = new ObjectId(productAddonChoiceViewModel.Id);

                if (productAddonChoiceViewModel.ActiveByDefault && productAddon.AddonType == ProductAddonType.SingleMultipleChoice)
                {
                    bool hasActiveChoice = productAddon.Choices?.Any(c => c.ActiveByDefault && c.Id != productAddonChoiceId) == true
                        || groupedChoices.FirstOrDefault(pa => pa.Key == productAddonChoiceViewModel.ProductAddonId)?.Any(c => c.ActiveByDefault && c.Id != productAddonChoiceViewModel.Id) == true;

                    if (hasActiveChoice)
                    {
                        string multiChoiceAddonActiveByDefault = localizer["errorMultiChoiceAddonActiveByDefault"];

                        string errorMessage = string.Format(localizer["errorImportProductsAddonsChoices"], i + 1, multiChoiceAddonActiveByDefault);

                        ContentResponse response = new ContentResponse()
                        {
                            Result = false,
                            Errors = new Dictionary<string, string>
                            {
                                { nameof(ImportProductsViewModel.ProductsAddonsChoices), errorMessage }
                            }
                        };

                        return response;
                    }
                }

                ProductAddonChoice productAddonChoice = new ProductAddonChoice()
                {
                    Id = productAddonChoiceId,
                    ArabicName = productAddonChoiceViewModel.ArabicName,
                    EnglishName = productAddonChoiceViewModel.EnglishName,
                    IsPaid = productAddonChoiceViewModel.IsPaid,
                    Price = productAddonChoiceViewModel.IsPaid ? productAddonChoiceViewModel.Price : 0M,
                    ActiveByDefault = productAddonChoiceViewModel.ActiveByDefault
                };

                FilterDefinition<StoreProducts> filter = Builders<StoreProducts>.Filter.Where(sp => sp.Id == categoryId);

                UpdateDefinition<StoreProducts> update = Builders<StoreProducts>.Update
                    .Push("Products.$[i].Addons.$[j].Choices", productAddonChoice);

                var arrayFilters = new List<ArrayFilterDefinition> {
                    new JsonArrayFilterDefinition<StoreProducts>($"{{'i._id': ObjectId('{productId}')}}"),
                    new JsonArrayFilterDefinition<StoreProducts>($"{{'j._id': ObjectId('{productAddonId}')}}")
                };

                var updateOptions = new UpdateOptions { ArrayFilters = arrayFilters };

                UpdateOneModel<StoreProducts> updateProductAddonsChoicesModel = new UpdateOneModel<StoreProducts>(filter, update)
                {
                    ArrayFilters = arrayFilters
                };

                productsWrites.Add(updateProductAddonsChoicesModel);
            }

            if (productsWrites.Count > 0)
            {
                BulkWriteResult<StoreProducts> writeProductsResult = await repository.StoresProducts.BulkWriteAsync(session, productsWrites);
            }

            return new ContentResponse()
            {
                Result = true
            };
        }
    }
}
