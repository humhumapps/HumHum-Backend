using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Admins.Stores;
using HumHum.Backend.ViewModels.Shared;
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
using X.PagedList;

namespace HumHum.Backend.Areas.Admins.Pages.Stores
{
    public class OffersModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<Offer> repository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "search")]
        public string Search { get; set; } = "";

        [FromQuery(Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; } = 10;

        [BindProperty(SupportsGet = true)]
        public AddOfferViewModel AddOfferViewModel { get; set; }

        [BindProperty]
        public EditOfferViewModel EditOfferViewModel { get; set; }

        public PagingViewModel<Offer> ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public OffersModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<Offer> repository,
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

            bool? isAuthorized = Admin?.IsAuthorized(Admin.OffersPermission);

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

            Expression<Func<Offer, bool>> offersFilterFilter;

            if (string.IsNullOrWhiteSpace(Search))
            {
                offersFilterFilter = s => true;
            }
            else
            {
                offersFilterFilter = o => o.ArabicTitle.Contains(Search)
                    || o.EnglishTitle.Contains(Search) || o.ArabicDescription.Contains(Search)
                    || o.EnglishDescription.Contains(Search);
            }

            (long count, IReadOnlyList<Offer> documents) results = await repository
                .GetManyAsync<Offer>(CurrentPage, PageSize, offersFilterFilter, null);

            ViewModel = new PagingViewModel<Offer>()
            {
                Items = results.documents,
                PagedItems = new StaticPagedList<Offer>(results.documents, CurrentPage, PageSize, (int)results.count),
                Count = (int)results.count
            };

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider,
            [FromServices] IDatabaseRepository<Store> storesRepository,
            [FromServices] IDatabaseRepository<Client> clientsRepository)
        {
            var validationContext = new ValidationContext(AddOfferViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            List<ObjectId> targetStores;

            if (AddOfferViewModel.TargetStores?.Any() == true)
            {
                targetStores = AddOfferViewModel.TargetStores.Select(s => new ObjectId(s)).ToList();

                FilterDefinition<Store> storesFilter = Builders<Store>.Filter.In(s => s.Id, targetStores);

                long count = await storesRepository.CountAsync(storesFilter);

                if (count < AddOfferViewModel.TargetStores.Count)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { "errorInvalidStoreId" , localizer["errorInvalidStoreId"] }
                };

                    return new JsonResult(response);
                }
            }
            else
            {
                targetStores = new List<ObjectId>();
            }

            List<ObjectId> targetClients;

            if (AddOfferViewModel.TargetClients?.Any() == true)
            {
                targetClients = AddOfferViewModel.TargetClients.Select(c => new ObjectId(c)).ToList();

                FilterDefinition<Client> clientsFilter = Builders<Client>.Filter.In(c => c.Id, targetClients);

                long count = await clientsRepository.CountAsync(clientsFilter);

                if (count < AddOfferViewModel.TargetClients.Count)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { "errorInvalidClientId" , localizer["errorInvalidClientId"] }
                };

                    return new JsonResult(response);
                }
            }
            else
            {
                targetClients = new List<ObjectId>();
            }

            //Don't set target stores to null
            Offer offer = new Offer()
            {
                ArabicTitle = AddOfferViewModel.ArabicTitle,
                EnglishTitle = AddOfferViewModel.EnglishTitle,
                ArabicDescription = AddOfferViewModel.ArabicDescription,
                EnglishDescription = AddOfferViewModel.EnglishDescription,
                DiscountType = AddOfferViewModel.DiscountType,
                AmountType = AddOfferViewModel.AmountType,
                Amount = AddOfferViewModel.Amount,
                UsageLimit = AddOfferViewModel.UsageLimit,
                RemainingUsage = AddOfferViewModel.UsageLimit,
                PurchaseAmount = AddOfferViewModel.PurchaseAmount,
                OfferStartTime = AddOfferViewModel.OfferStartTime != null ? DateTime.SpecifyKind(AddOfferViewModel.OfferStartTime.Value, DateTimeKind.Utc) : null,
                OfferEndTime = AddOfferViewModel.OfferEndTime != null ? DateTime.SpecifyKind(AddOfferViewModel.OfferEndTime.Value, DateTimeKind.Utc) : null,
                BeginningDate = AddOfferViewModel.BeginningDate != null ? DateTime.SpecifyKind(AddOfferViewModel.BeginningDate.Value, DateTimeKind.Utc) : null,
                ExpirationDate = AddOfferViewModel.ExpirationDate != null ? DateTime.SpecifyKind(AddOfferViewModel.ExpirationDate.Value, DateTimeKind.Utc) : null,
                TargetStores = targetStores,
                TargetClients = targetClients?.Count > 0 ? targetClients : null,
                ClientDailyLimit = AddOfferViewModel.ClientDailyLimit,
                IsActive = AddOfferViewModel.IsActive,
                Position = AddOfferViewModel.Position
            };

            DatabaseOperationResult operationResult = await repository.InsertOneAsync(offer);

            if (operationResult.Result)
            {
                response.Result = true;
            }
            else
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral" , localizer["errorGeneral"] }
                };
            }

            return new JsonResult(response);
        }

        public async Task<JsonResult> OnPostEdit([FromServices] IServiceProvider serviceProvider,
            [FromServices] IDatabaseRepository<Store> storesRepository,
            [FromServices] IDatabaseRepository<Client> clientsRepository)
        {
            var validationContext = new ValidationContext(EditOfferViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId documentCategoryId = new ObjectId(EditOfferViewModel.Id);

            Expression<Func<Offer, bool>> filter = o => o.Id == documentCategoryId;

            Offer offer = await repository.GetOneAsync(filter);

            if (offer == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorOfferNotFound" , localizer["errorOfferNotFound"].Value }
                };

                return new JsonResult(response);
            }

            int? remainingUsage;

            if (offer.UsageLimit != null && offer.RemainingUsage != null && EditOfferViewModel.UsageLimit != null)
            {
                int gap = offer.UsageLimit.Value - offer.RemainingUsage.Value;

                if (EditOfferViewModel.UsageLimit.Value < gap)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(EditOfferViewModel.UsageLimit) , localizer["errorInvalidUsageLimit"].Value }
                };

                    return new JsonResult(response);
                }

                remainingUsage = offer.RemainingUsage + (EditOfferViewModel.UsageLimit.Value - offer.UsageLimit.Value);
            }
            else
            {
                remainingUsage = null;
            }

            List<ObjectId> targetedStores = EditOfferViewModel.TargetStores?.Select(s => new ObjectId(s)).ToList();

            if (targetedStores?.Any() == true)
            {
                FilterDefinition<Store> storesFilter = Builders<Store>.Filter.In(s => s.Id, targetedStores);

                long count = await storesRepository.CountAsync(storesFilter);

                if (count < EditOfferViewModel.TargetStores.Count)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { "errorInvalidStoreId" , localizer["errorInvalidStoreId"].Value }
                };

                    return new JsonResult(response);
                }
            }

            List<ObjectId> targetClients;

            if (EditOfferViewModel.TargetClients?.Any() == true)
            {
                targetClients = EditOfferViewModel.TargetClients.Select(c => new ObjectId(c)).ToList();

                FilterDefinition<Client> clientsFilter = Builders<Client>.Filter.In(c => c.Id, targetClients);

                long count = await clientsRepository.CountAsync(clientsFilter);

                if (count < EditOfferViewModel.TargetClients.Count)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { "errorInvalidClientId" , localizer["errorInvalidClientId"] }
                };

                    return new JsonResult(response);
                }
            }
            else
            {
                targetClients = new List<ObjectId>();
            }

            var update = Builders<Offer>.Update
                .Set(o => o.ArabicTitle, EditOfferViewModel.ArabicTitle)
                .Set(o => o.EnglishTitle, EditOfferViewModel.EnglishTitle)
                .Set(o => o.ArabicDescription, EditOfferViewModel.ArabicDescription)
                .Set(o => o.EnglishDescription, EditOfferViewModel.EnglishDescription)
                .Set(o => o.DiscountType, EditOfferViewModel.DiscountType)
                .Set(o => o.AmountType, EditOfferViewModel.AmountType)
                .Set(o => o.Amount, EditOfferViewModel.Amount)
                .Set(o => o.UsageLimit, EditOfferViewModel.UsageLimit)
                .Set(o => o.RemainingUsage, remainingUsage)
                .Set(o => o.PurchaseAmount, EditOfferViewModel.PurchaseAmount)
                .Set(o => o.OfferStartTime, EditOfferViewModel.OfferStartTime != null ? DateTime.SpecifyKind(EditOfferViewModel.OfferStartTime.Value, DateTimeKind.Utc) : null)
                .Set(o => o.OfferEndTime, EditOfferViewModel.OfferEndTime != null ? DateTime.SpecifyKind(EditOfferViewModel.OfferEndTime.Value, DateTimeKind.Utc) : null)
                .Set(o => o.BeginningDate, EditOfferViewModel.BeginningDate != null ? DateTime.SpecifyKind(EditOfferViewModel.BeginningDate.Value, DateTimeKind.Utc) : null)
                .Set(o => o.ExpirationDate, EditOfferViewModel.ExpirationDate != null ? DateTime.SpecifyKind(EditOfferViewModel.ExpirationDate.Value, DateTimeKind.Utc) : null)
                .Set(o => o.TargetStores, targetedStores?.Count > 0 ? targetedStores : null)
                .Set(o => o.TargetClients, targetClients?.Count > 0 ? targetClients : null)
                .Set(o => o.ClientDailyLimit, EditOfferViewModel.ClientDailyLimit)
                .Set(o => o.IsActive, EditOfferViewModel.IsActive)
                .Set(o => o.Position, EditOfferViewModel.Position);

            DatabaseOperationResult operationResult = await repository.UpdateOneAsync(filter, update);

            if (operationResult.Result)
            {
                response.Result = true;
            }
            else
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral" , localizer["errorGeneral"] }
                };
            }

            return new JsonResult(response);
        }

        public async Task<IActionResult> OnPostDelete([FromForm] string Id,
            [FromServices] IDeletionTransactionalRepository deletionRepository)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorOfferNotFound"],
                TargetArea = "Admins",
                TargetPage = "/Stores/Offers"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId offerId = new ObjectId(Id);

            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("_id", offerId);

            bool doesExist = await repository.CountAsync(filter) > 0;

            if (!doesExist)
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            DatabaseOperationResult operationResult = await deletionRepository.DeleteAsync<Offer>(filter);

            if (operationResult.Result)
            {
                return RedirectToPage("/Stores/Offers", new { area = "Admins" });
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

        public async Task<JsonResult> OnGetSelectedStores([FromServices] IDatabaseRepository<Store> storesRepository,
            [FromQuery] string selectedStores, string lang = Const.Application.ArabicLanguage)
        {
            List<ObjectId> selectedStoresIds = await JsonConvertUtils.DeserializeAsync<List<ObjectId>>(selectedStores)
                ?? new List<ObjectId>();

            FilterDefinition<Store> storesFilter = Builders<Store>.Filter.In(s => s.Id, selectedStoresIds);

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

            List<PaginationItem> stores = await storesRepository.GetManyAsAsync(storesFilter, projection);

            return new JsonResult(stores);
        }

        public async Task<JsonResult> OnGetClients([FromServices] IDatabaseRepository<Client> clientsRepository,
            string search, int page = 1, int pageSize = 50)
        {
            Expression<Func<Client, bool>> clientsFilter;

            if (string.IsNullOrWhiteSpace(search))
            {
                clientsFilter = c => true;
            }
            else
            {
                clientsFilter = c => c.Name.Contains(search) || c.MobileNumber.Contains(search)
                    || c.Email.Contains(search);
            }

            ProjectionDefinition<Client, UserInfo> projection = Builders<Client>.Projection.As<UserInfo>();

            (long count, IReadOnlyList<UserInfo> documents) clients = await clientsRepository
                .GetManyAsync(page, pageSize, clientsFilter, projection);

            double pagesCount = clients.count / pageSize;

            bool more = page < Math.Ceiling(pagesCount);

            PaginationModel model = new PaginationModel()
            {
                Results = clients.documents.Select(c => new UserPaginationItem()
                {
                    Id = c.Id,
                    Text = $"{c.Name} - {c.MobileNumber}"
                }),
                Pagination = new Dictionary<string, bool>
                {
                    { "more" , more }
                }
            };

            return new JsonResult(model);
        }

        public async Task<JsonResult> OnGetSelectedClients([FromServices] IDatabaseRepository<Client> clientsRepository,
            [FromQuery] string selectedClients)
        {
            List<ObjectId> selectedClientsIds = await JsonConvertUtils.DeserializeAsync<List<ObjectId>>(selectedClients)
                ?? new List<ObjectId>();

            FilterDefinition<Client> clientsFilter = Builders<Client>.Filter.In(c => c.Id, selectedClientsIds);

            ProjectionDefinition<Client, UserInfo> projection = Builders<Client>.Projection.As<UserInfo>();

            List<UserInfo> clientsInfo = await clientsRepository.GetManyAsAsync(clientsFilter, projection);

            IEnumerable<UserPaginationItem> clients = clientsInfo.Select(c => new UserPaginationItem()
            {
                Id = c.Id,
                Text = $"{c.Name} - {c.MobileNumber}"
            });

            return new JsonResult(clients);
        }
    }
}
