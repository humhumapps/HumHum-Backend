using Hangfire;
using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Reports;
using HumHum.Backend.ViewModels.Admins.Stores;
using HumHum.Backend.ViewModels.Admins.Stores.Products;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Shared.Stores;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;
using X.PagedList;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Admins.Pages.Stores
{
    public class IndexModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<Store> storesRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        public GeoConfiguration GeoConfiguration { get; set; }

        [FromQuery(Name = "search")]
        public string Search { get; set; } = "";

        [FromQuery(Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; } = 10;

        [FromQuery(Name = "stores")]
        public string Stores { get; set; } = "";

        [FromQuery(Name = "storesStatus")]
        public string StoresStatus { get; set; } = "";

        [FromQuery(Name = "sort")]
        public string Sort { get; set; } = "";

        [BindProperty]
        public StoreViewModel ShowStoreViewModel { get; set; }

        [BindProperty]
        public AddStoreViewModel AddStoreViewModel { get; set; }

        [BindProperty]
        public EditStoreViewModel EditStoreViewModel { get; set; }

        [BindProperty]
        public ImportProductsViewModel ImportProductsViewModel { get; set; }

        [BindProperty]
        public ExportStoresViewModel ExportStoresViewModel { get; set; }

        public PagingViewModel<StoreViewModel> ViewModel { get; set; }

        public List<StoreCategory> StoresCategories { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public IndexModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<Store> storesRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.storesRepository = storesRepository;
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

        public async Task<IActionResult> OnGet([FromServices] IOptions<GeoConfiguration> geoConfiguration,
            [FromServices] IStoresRepository storesRepository,
            [FromServices] IDatabaseRepository<StoreCategory> storesCategoriesRepository)
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.StoresPermission);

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

            GeoConfiguration = geoConfiguration.Value;

            StoresCategories = await storesCategoriesRepository.GetAllAsync();

            FilterDefinition<Store> storesFilter = null;

            switch (StoresStatus)
            {
                case "active":
                    storesFilter = Builders<Store>.Filter.Eq(s => s.IsActive, true);
                    break;
                case "inactive":
                    storesFilter = Builders<Store>.Filter.Eq(s => s.IsActive, false);
                    break;
                default:
                    storesFilter = null;
                    break;
            }

            if (!string.IsNullOrWhiteSpace(Search))
            {
                FilterDefinition<Store> storesNameFilter = Builders<Store>.Filter.Where(s => s.ArabicName.Contains(Search) || s.EnglishName.Contains(Search));

                if (storesFilter != null)
                {
                    storesFilter &= storesNameFilter;
                }
                else
                {
                    storesFilter = storesNameFilter;
                }
            }

            Expression<Func<StoreViewModel, bool>> storesViewModelFilter;

            switch (Stores)
            {
                case "contracted":
                    storesViewModelFilter = s => s.Branches.Any(b => b.EmployeeId != null);
                    break;
                case "notContracted":
                    storesViewModelFilter = s => !s.Branches.Any(b => b.EmployeeId != null);
                    break;
                default:
                    storesViewModelFilter = null;
                    break;
            }

            (long count, IReadOnlyList<StoreViewModel> documents) results = await storesRepository
                .GetStoresAsync(CurrentPage, PageSize, storesFilter, storesViewModelFilter, Sort);

            ViewModel = new PagingViewModel<StoreViewModel>()
            {
                Items = results.documents,
                PagedItems = new StaticPagedList<StoreViewModel>(results.documents, CurrentPage, PageSize, (int)results.count),
                Count = (int)results.count
            };

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider,
            [FromServices] IFilesService filesService, [FromServices] IStorageService storageService)
        {
            var validationContext = new ValidationContext(AddStoreViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId storeId = ObjectId.GenerateNewId();

            string fileName = filesService.CreateFileName(storeId.ToString(), AddStoreViewModel.Image);

            (bool result, string url) imageUploadResult = await storageService.StoreFileAsync(storageService
                .GetConfiguration().StoresContainer, fileName, AddStoreViewModel.Image, true);

            if (!imageUploadResult.result)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { nameof(AddStoreViewModel.Image) , localizer["errorUploadStoreImage"].Value }
                };

                return new JsonResult(response);
            }

            List<string> menuImagesUrls = new List<string>();

            if (AddStoreViewModel.MenuImages != null)
            {
                for (int i = 0; i < AddStoreViewModel.MenuImages.Count; i++)
                {
                    IFormFile menuImage = AddStoreViewModel.MenuImages[i];

                    string menuImageFileName = $"{storeId}_{ObjectId.GenerateNewId()}";

                    string menuImageFullFileName = filesService.CreateFileName(menuImageFileName, menuImage);

                    (bool result, string url) menuImageUploadResult = await storageService.StoreFileAsync(storageService
                        .GetConfiguration().MenusContainer, menuImageFullFileName, menuImage, true);

                    if (menuImageUploadResult.result)
                    {
                        menuImagesUrls.Add(menuImageUploadResult.url);
                    }
                    else
                    {
                        response.Result = false;
                        response.Errors = new Dictionary<string, string> {
                            { "errorUploadMenuImages" , localizer["errorUploadMenuImages"].Value }
                        };

                        return new JsonResult(response);
                    }
                }
            }

            decimal? commissionAmount = AddStoreViewModel.CommissionType != null ? AddStoreViewModel.CommissionAmount : null;

            List<ObjectId> categories = AddStoreViewModel.StoresCategories.Select(s => ObjectId.Parse(s)).ToList();

            Store store = new Store()
            {
                Id = storeId,
                Categories = categories,
                ArabicName = AddStoreViewModel.ArabicName,
                EnglishName = AddStoreViewModel.EnglishName,
                MinimumOrderAmount = AddStoreViewModel.MinimumOrderAmount,
                CommissionType = AddStoreViewModel.CommissionType,
                CommissionAmount = commissionAmount,
                Rating = 5.0,
                Image = imageUploadResult.url,
                MenuImages = menuImagesUrls,
                IsActive = AddStoreViewModel.IsActive,
                IsCashOnly = AddStoreViewModel.IsCashOnly,
                TopListPosition = AddStoreViewModel.AddToTopList ? AddStoreViewModel.TopListPosition : null,
                Email = AddStoreViewModel.Email
            };

            DatabaseOperationResult operationResult = await storesRepository.InsertOneAsync(store);

            if (operationResult.Result)
            {
                response.Result = true;
            }
            else
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral", localizer["errorGeneral"].Value }
                };
            }

            return new JsonResult(response);
        }

        public async Task<JsonResult> OnPostEdit([FromServices] IServiceProvider serviceProvider,
            [FromServices] IFilesService filesService, [FromServices] IStorageService storageService)
        {
            var validationContext = new ValidationContext(EditStoreViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId storeId = new ObjectId(EditStoreViewModel.Id);

            Expression<Func<Store, bool>> filter = s => s.Id == storeId;

            Store store = await storesRepository.GetOneAsync(filter);

            if (store == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorStoreNotFound" , localizer["errorStoreNotFound"].Value }
                };

                return new JsonResult(response);
            }

            decimal? commissionAmount = EditStoreViewModel.CommissionType != null ? EditStoreViewModel.CommissionAmount : null;

            List<ObjectId> categories = EditStoreViewModel.StoresCategories.Select(s => ObjectId.Parse(s)).ToList();

            var update = Builders<Store>.Update
                .Set(s => s.Categories, categories)
                .Set(s => s.ArabicName, EditStoreViewModel.ArabicName)
                .Set(s => s.EnglishName, EditStoreViewModel.EnglishName)
                .Set(s => s.MinimumOrderAmount, EditStoreViewModel.MinimumOrderAmount)
                .Set(s => s.CommissionType, EditStoreViewModel.CommissionType)
                .Set(s => s.CommissionAmount, commissionAmount)
                .Set(s => s.IsActive, EditStoreViewModel.IsActive)
                .Set(s => s.IsCashOnly, EditStoreViewModel.IsCashOnly)
                .Set(s => s.TopListPosition, EditStoreViewModel.AddToTopList ? EditStoreViewModel.TopListPosition : null)
                .Set(s => s.Email, EditStoreViewModel.Email);

            if (EditStoreViewModel.Image != null)
            {
                string fileName = filesService.CreateFileName(storeId.ToString(), EditStoreViewModel.Image);

                (bool result, string url) imageUploadResult = await storageService.StoreFileAsync(storageService
                    .GetConfiguration().StoresContainer, fileName, EditStoreViewModel.Image, true);

                if (!imageUploadResult.result)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(EditStoreViewModel.Image) , localizer["errorUploadStoreImage"].Value }
                };

                    return new JsonResult(response);
                }

                update = update.Set(s => s.Image, imageUploadResult.url);
            }

            List<string> menuImagesUrls = store.MenuImages.Except(EditStoreViewModel.DeletedImageUrls).ToList();

            if (EditStoreViewModel.MenuImages != null)
            {
                for (int i = 0; i < EditStoreViewModel.MenuImages.Count; i++)
                {
                    IFormFile menuImage = EditStoreViewModel.MenuImages[i];

                    string menuImageFileName = $"{storeId}_{ObjectId.GenerateNewId()}";

                    string menuImageFullFileName = filesService.CreateFileName(menuImageFileName, menuImage);

                    (bool result, string url) menuImageUploadResult = await storageService.StoreFileAsync(storageService
                        .GetConfiguration().MenusContainer, menuImageFullFileName, menuImage, true);

                    if (menuImageUploadResult.result)
                    {
                        menuImagesUrls.Add(menuImageUploadResult.url);
                    }
                    else
                    {
                        response.Result = false;
                        response.Errors = new Dictionary<string, string> {
                            { "errorUploadMenuImages" , localizer["errorUploadMenuImages"].Value }
                        };

                        return new JsonResult(response);
                    }
                }
            }

            update = update.Set(s => s.MenuImages, menuImagesUrls);

            DatabaseOperationResult operationResult = await storesRepository.UpdateOneAsync(filter, update);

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

                if (innerException.Contains(StoreCategory.ArabicNameUniqueIndex, StringComparison.OrdinalIgnoreCase))
                {
                    errorMessage = new(nameof(EditStoreViewModel.ArabicName), localizer["errorDuplicateStoreArabicName"].Value);
                }
                else if (innerException.Contains(StoreCategory.EnglishNameUniqueIndex, StringComparison.OrdinalIgnoreCase))
                {
                    errorMessage = new(nameof(EditStoreViewModel.EnglishName), localizer["errorDuplicateStoreEnglishName"].Value);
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
                Message = localizer["errorStoreNotFound"],
                TargetArea = "Admins",
                TargetPage = "Stores/Index"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId storeId = new ObjectId(Id);

            FilterDefinition<Store> filter = Builders<Store>.Filter.Eq(s => s.Id, storeId);

            Store store = await storesRepository.GetOneAsync(filter);

            if (store == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            FilterDefinition<BsonDocument> deleteionFilter = Builders<BsonDocument>.Filter.Eq("_id", storeId);

            FilterDefinition<Coupon> couponsFilter = Builders<Coupon>.Filter.Ne(c => c.TargetStores, null);

            UpdateDefinition<Coupon> couponsUpdate = Builders<Coupon>.Update
                .Pull(c => c.TargetStores, storeId);

            DatabaseOperationResult operationResult = await deletionRepository
                .DeleteThenUpdateAsync<Store, Coupon>(deleteionFilter, couponsFilter, couponsUpdate);

            if (operationResult.Result)
            {
                string fileName = store.Image.Split("/").Last();

                await storageService.DeleteFileAsync(storageService
                                    .GetConfiguration().StoresContainer, fileName);

                BackgroundJob.Enqueue(() => storageService.DeleteFilesAsync(storageService
                    .GetConfiguration().MenusContainer, Id));

                return RedirectToPage("/Stores/Index", new { area = "Admins" });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }

        public async Task<JsonResult> OnPostImportProducts([FromServices] IServiceProvider serviceProvider,
            [FromServices] IImportProductsService importProductsService)
        {
            var validationContext = new ValidationContext(ImportProductsViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            response = await importProductsService.ImportProductsAsync(ImportProductsViewModel);

            return new JsonResult(response);
        }

        public async Task<IActionResult> OnPostExportStores([FromServices] IReportsService reportsService)
        {
            ReportResultViewModel report = await reportsService.GetStoresDetailsReport(ExportStoresViewModel.StoresStatus, ExportStoresViewModel.Search, ExportStoresViewModel.Stores, ExportStoresViewModel.Sort);

            if (report.File.Position != 0)
            {
                report.File.Seek(0, SeekOrigin.Begin);
            }

            return File(report.File, Formats.ExcelSheetMimeType, report.FileName);
        }

        public async Task<JsonResult> OnGetStoresCategories([FromServices] IDatabaseRepository<StoreCategory> storesCategoriesRepository,
            [FromQuery] string search, [FromQuery] int page, [FromQuery] int pageSize, [FromQuery] string lang = Const.Application.ArabicLanguage)
        {
            Expression<Func<StoreCategory, bool>> storesFilter;

            if (string.IsNullOrWhiteSpace(search))
            {
                storesFilter = s => true;
            }
            else
            {
                storesFilter = s => s.ArabicName.Contains(search) || s.EnglishName.Contains(search);
            }

            ProjectionDefinition<StoreCategory, StoreCategory> projection = Builders<StoreCategory>.Projection
                .Include(s => s.ArabicName)
                .Include(s => s.EnglishName);

            (long count, IReadOnlyList<StoreCategory> documents) storesCategories = await storesCategoriesRepository
                .GetManyAsync(page, pageSize, storesFilter, projection);

            double pagesCount = storesCategories.count / pageSize;

            bool more = page < Math.Ceiling(pagesCount);

            Func<StoreCategory, PaginationItem> expression;

            if (lang == Const.Application.ArabicLanguage)
            {
                expression = s => new PaginationItem()
                {
                    Id = s.Id,
                    Text = s.ArabicName
                };
            }
            else
            {
                expression = s => new PaginationItem()
                {
                    Id = s.Id,
                    Text = s.EnglishName
                };
            }

            PaginationModel model = new PaginationModel()
            {
                Results = storesCategories.documents.Select(expression),
                Pagination = new Dictionary<string, bool>
                {
                    { "more" , more }
                }
            };

            return new JsonResult(model);
        }

        public async Task<JsonResult> OnGetSelectedStoresCategories([FromServices] IDatabaseRepository<StoreCategory> storesCategoriesRepository,
            string selectedStoresCategories, string lang = Application.ArabicLanguage)
        {
            List<ObjectId> selectedStoresIds = await JsonConvertUtils.DeserializeAsync<List<ObjectId>>(selectedStoresCategories)
                ?? new List<ObjectId>();

            FilterDefinition<StoreCategory> storesFilter = Builders<StoreCategory>.Filter.In(s => s.Id, selectedStoresIds);

            Expression<Func<StoreCategory, PaginationItem>> expression;

            if (lang == Application.ArabicLanguage)
            {
                expression = s => new PaginationItem()
                {
                    Id = s.Id,
                    Text = s.ArabicName
                };
            }
            else
            {
                expression = s => new PaginationItem()
                {
                    Id = s.Id,
                    Text = s.EnglishName
                };
            }

            ProjectionDefinition<StoreCategory, PaginationItem> projection = Builders<StoreCategory>.Projection.Expression(expression);

            List<PaginationItem> storesCategories = await storesCategoriesRepository.GetManyAsAsync(storesFilter, projection);

            return new JsonResult(storesCategories);
        }
    }
}
