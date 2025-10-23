using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins;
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

namespace HumHum.Backend.Areas.Admins.Pages
{
    public class AdvertisementsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<Advertisement> repository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [BindProperty]
        public AddAdvertisementViewModel AddAdvertisementViewModel { get; set; }

        [BindProperty]
        public EditAdvertisementViewModel EditAdvertisementViewModel { get; set; }

        public List<AdvertisementViewModel> Advertisements { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public AdvertisementsModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<Advertisement> repository,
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

            bool? isAuthorized = Admin?.IsAuthorized(Admin.AdvertisementsPermission);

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

            SortDefinition<Advertisement> sort = Builders<Advertisement>.Sort.Ascending(a => a.Position);

            LookupStageDefinition<Advertisement> lookupStage = new LookupStageDefinition<Advertisement>()
            {
                InnerCollectionName = DatabaseDocumentUtils.GetCollectionName<Store>(),
                OuterKey = new ExpressionFieldDefinition<Advertisement, ObjectId?>(a => a.StoreId).RenderField(),
                InnerKey = new ExpressionFieldDefinition<Store, ObjectId>(s => s.Id).RenderField(),
                ResultField = new ExpressionFieldDefinition<AdvertisementViewModel, StoreDataViewModel>(a => a.Store).RenderField()
            };

            FilterDefinition<Advertisement> filter = Builders<Advertisement>.Filter.Empty;

            Advertisements = await repository.GetAllJoinedAsync<AdvertisementViewModel>(lookupStage, null, filter, null, sort: sort);

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider,
            [FromServices] IDatabaseRepository<Store> storesRepository,
            [FromServices] IFilesService filesService, [FromServices] IStorageService storageService)
        {
            var validationContext = new ValidationContext(AddAdvertisementViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            string link;
            ObjectId? storeId;

            if (AddAdvertisementViewModel.AdvertisementType == AdvertisementType.Store)
            {
                link = null;
                storeId = new ObjectId(AddAdvertisementViewModel.StoreId);

                FilterDefinition<Store> storesFilter = Builders<Store>.Filter.Eq(s => s.Id, storeId.Value);

                long count = await storesRepository.CountAsync(storesFilter);

                if (count < 1)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(AddAdvertisementViewModel.StoreId) , localizer["errorStoreNotFound"].Value }
                };

                    return new JsonResult(response);
                }
            }
            else
            {
                link = AddAdvertisementViewModel.Link;
                storeId = null;
            }

            ObjectId advertisementId = ObjectId.GenerateNewId();

            string fileName = filesService.CreateFileName(advertisementId.ToString(), AddAdvertisementViewModel.Image);

            (bool result, string url) imageUploadResult = await storageService.StoreFileAsync(storageService
                .GetConfiguration().AdvertisementsContainer, fileName, AddAdvertisementViewModel.Image, true);

            if (!imageUploadResult.result)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { nameof(AddAdvertisementViewModel.Image) , localizer["errorUploadAdvertisementImage"].Value }
                };

                return new JsonResult(response);
            }

            Advertisement advertisement = new Advertisement()
            {
                Id = advertisementId,
                Position = AddAdvertisementViewModel.Position,
                AdvertisementType = AddAdvertisementViewModel.AdvertisementType,
                Link = link,
                StoreId = storeId,
                Image = imageUploadResult.url
            };

            DatabaseOperationResult operationResult = await repository.InsertOneAsync(advertisement);

            if (operationResult.Result)
            {
                response.Result = true;
            }
            else
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral", localizer["errorGeneral"] }
                };
            }

            return new JsonResult(response);
        }

        public async Task<JsonResult> OnPostEdit([FromServices] IServiceProvider serviceProvider,
            [FromServices] IDatabaseRepository<Store> storesRepository,
            [FromServices] IFilesService filesService, [FromServices] IStorageService storageService)
        {
            var validationContext = new ValidationContext(EditAdvertisementViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId advertisementId = new ObjectId(EditAdvertisementViewModel.Id);

            Expression<Func<Advertisement, bool>> filter = a => a.Id == advertisementId;

            Advertisement advertisement = await repository.GetOneAsync(filter);

            if (advertisement == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorAdvertisementNotFound" , localizer["errorAdvertisementNotFound"].Value }
                };

                return new JsonResult(response);
            }

            string link;
            ObjectId? storeId;

            if (EditAdvertisementViewModel.AdvertisementType == AdvertisementType.Store)
            {
                link = null;
                storeId = new ObjectId(EditAdvertisementViewModel.StoreId);

                FilterDefinition<Store> storesFilter = Builders<Store>.Filter.Eq(s => s.Id, storeId.Value);

                long count = await storesRepository.CountAsync(storesFilter);

                if (count < 1)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(EditAdvertisementViewModel.StoreId) , localizer["errorStoreNotFound"].Value }
                };

                    return new JsonResult(response);
                }
            }
            else
            {
                link = EditAdvertisementViewModel.Link;
                storeId = null;
            }

            var update = Builders<Advertisement>.Update
                .Set(a => a.Position, EditAdvertisementViewModel.Position)
                .Set(a => a.AdvertisementType, EditAdvertisementViewModel.AdvertisementType)
                .Set(a => a.StoreId, storeId)
                .Set(a => a.Link, link);

            if (EditAdvertisementViewModel.Image != null)
            {
                string fileName = filesService.CreateFileName(advertisementId.ToString(), EditAdvertisementViewModel.Image);

                (bool result, string url) imageUploadResult = await storageService.StoreFileAsync(storageService
                    .GetConfiguration().AdvertisementsContainer, fileName, EditAdvertisementViewModel.Image, true);

                if (!imageUploadResult.result)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { "errorUploadAdvertisementImage" , localizer["errorUploadAdvertisementImage"].Value }
                };

                    return new JsonResult(response);
                }

                update = update.Set(a => a.Image, imageUploadResult.url);
            }

            DatabaseOperationResult operationResult = await repository.UpdateOneAsync(filter, update);

            if (operationResult.Result)
            {
                response.Result = true;
            }
            else
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral", localizer["errorGeneral"] }
                };
            }

            return new JsonResult(response);
        }

        public async Task<IActionResult> OnPostDelete([FromForm] string Id,
            [FromServices] IDeletionTransactionalRepository deletionRepository,
            [FromServices] IStorageService storageService)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorAdvertisementNotFound"],
                TargetArea = "Admins",
                TargetPage = "Advertisements"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId advertisementId = new ObjectId(Id);

            FilterDefinition<Advertisement> filter = Builders<Advertisement>.Filter.Eq(a => a.Id, advertisementId);

            Advertisement advertisements = await repository.GetOneAsync(filter);

            if (advertisements == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            FilterDefinition<BsonDocument> deleteionFilter = Builders<BsonDocument>.Filter.Eq("_id", advertisementId);

            DatabaseOperationResult operationResult = await deletionRepository.DeleteAsync<Advertisement>(deleteionFilter);

            if (operationResult.Result)
            {
                string fileName = advertisements.Image.Split("/").Last();

                await storageService.DeleteFileAsync(storageService.GetConfiguration().AdvertisementsContainer, fileName);

                return RedirectToPage("/Advertisements", new { area = "Admins" });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }

        public async Task<JsonResult> OnGetStores([FromServices] IDatabaseRepository<Store> storesRepository,
            [FromQuery] string search, [FromQuery] int page, [FromQuery] int pageSize, [FromQuery] string lang = Const.Application.ArabicLanguage)
        {
            Expression<Func<Store, bool>> storesFilter;

            if (string.IsNullOrWhiteSpace(search))
            {
                storesFilter = s => true;
            }
            else
            {
                storesFilter = s => s.ArabicName.Contains(search) || s.EnglishName.Contains(search);
            }

            ProjectionDefinition<Store, Store> projection = Builders<Store>.Projection
                .Include(s => s.ArabicName)
                .Include(s => s.EnglishName);

            (long count, IReadOnlyList<Store> documents) stores = await storesRepository
                .GetManyAsync(page, pageSize, storesFilter, projection);

            double pagesCount = stores.count / pageSize;

            bool more = page < Math.Ceiling(pagesCount);

            Func<Store, PaginationItem> expression;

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
                Results = stores.documents.Select(expression),
                Pagination = new Dictionary<string, bool>
                {
                    { "more" , more }
                }
            };

            return new JsonResult(model);
        }

        public async Task<JsonResult> OnGetSelectedStore([FromServices] IDatabaseRepository<Store> storesRepository,
            [FromQuery] string selectedStore, string lang = Const.Application.ArabicLanguage)
        {
            ObjectId selectedStoreId = new ObjectId(selectedStore);

            FilterDefinition<Store> storesFilter = Builders<Store>.Filter.Eq(s => s.Id, selectedStoreId);

            Expression<Func<Store, PaginationItem>> expression;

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

            ProjectionDefinition<Store, PaginationItem> projection = Builders<Store>.Projection.Expression(expression);

            PaginationItem store = await storesRepository.GetOneAsAsync(storesFilter, projection);

            return new JsonResult(new List<PaginationItem>() { store });
        }
    }
}
