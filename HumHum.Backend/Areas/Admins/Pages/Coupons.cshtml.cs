using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins;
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

namespace HumHum.Backend.Areas.Admins.Pages
{
    public class CouponsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<Coupon> repository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "search")]
        public string Search { get; set; } = "";

        [FromQuery(Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; } = 10;

        [BindProperty(SupportsGet = true)]
        public AddCouponViewModel AddCouponViewModel { get; set; }

        [BindProperty]
        public EditCouponViewModel EditCouponViewModel { get; set; }

        public PagingViewModel<Coupon> ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public CouponsModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<Coupon> repository,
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

        public async Task<IActionResult> OnGet([FromServices] IEncryptionService encryptionService)
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.CouponsPermission);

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

            Expression<Func<Coupon, bool>> couponsFilter;

            if (string.IsNullOrWhiteSpace(Search))
            {
                couponsFilter = s => true;
            }
            else
            {
                couponsFilter = s => s.SerialNumber.Contains(Search);
            }

            (long count, IReadOnlyList<Coupon> documents) results = await repository
                .GetManyAsync<Coupon>(CurrentPage, PageSize, couponsFilter, null);

            ViewModel = new PagingViewModel<Coupon>()
            {
                Items = results.documents,
                PagedItems = new StaticPagedList<Coupon>(results.documents, CurrentPage, PageSize, (int)results.count),
                Count = (int)results.count
            };

            AddCouponViewModel.SerialNumber = await encryptionService.GenerateRandomSerialAsync(false, 6);

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider,
            [FromServices] IDatabaseRepository<Store> storesRepository)
        {
            var validationContext = new ValidationContext(AddCouponViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            List<ObjectId> targetStores;

            if (AddCouponViewModel.TargetStores?.Any() == true)
            {
                targetStores = AddCouponViewModel.TargetStores.Select(s => new ObjectId(s)).ToList();

                FilterDefinition<Store> storesFilter = Builders<Store>.Filter.In(s => s.Id, targetStores);

                long count = await storesRepository.CountAsync(storesFilter);

                if (count < AddCouponViewModel.TargetStores.Count)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { "errorInvalidStoreId" , localizer["errorInvalidStoreId"].Value }
                };

                    return new JsonResult(response);
                }
            }
            else
            {
                targetStores = new List<ObjectId>();
            }

            Coupon coupon = new Coupon()
            {
                SerialNumber = AddCouponViewModel.SerialNumber,
                DiscountType = AddCouponViewModel.DiscountType,
                AmountType = AddCouponViewModel.AmountType,
                Amount = AddCouponViewModel.Amount,
                UsageLimit = AddCouponViewModel.UsageLimit,
                RemainingUsage = AddCouponViewModel.UsageLimit,
                PurchaseAmount = AddCouponViewModel.PurchaseAmount,
                IsCashback = AddCouponViewModel.IsCashback,
                IsForNewClients = AddCouponViewModel.IsForNewClients,
                BeginningDate = AddCouponViewModel.BeginningDate != null ? DateTime.SpecifyKind(AddCouponViewModel.BeginningDate.Value, DateTimeKind.Utc) : null,
                ExpirationDate = AddCouponViewModel.ExpirationDate != null ? DateTime.SpecifyKind(AddCouponViewModel.ExpirationDate.Value, DateTimeKind.Utc) : null,
                TargetStores = targetStores,
                Clients = new List<ObjectId>(),
                UnregisteredClients = new List<string>(),
                IsActive = AddCouponViewModel.IsActive
            };

            DatabaseOperationResult operationResult = await repository.InsertOneAsync(coupon);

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

                if (innerException.IndexOf(Coupon.SerialNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddCouponViewModel.SerialNumber), localizer["errorDuplicateCouponSerialNumber"].Value);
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

        public async Task<JsonResult> OnPostEdit([FromServices] IServiceProvider serviceProvider,
            [FromServices] IDatabaseRepository<Store> storesRepository)
        {
            var validationContext = new ValidationContext(EditCouponViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId documentCategoryId = new ObjectId(EditCouponViewModel.Id);

            Expression<Func<Coupon, bool>> filter = c => c.Id == documentCategoryId;

            Coupon coupon = await repository.GetOneAsync(filter);

            if (coupon == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCouponNotFound" , localizer["errorCouponNotFound"].Value }
                };

                return new JsonResult(response);
            }

            int? remainingUsage;

            if (coupon.UsageLimit != null && coupon.RemainingUsage != null && EditCouponViewModel.UsageLimit != null)
            {
                int gap = coupon.UsageLimit.Value - coupon.RemainingUsage.Value;

                if (EditCouponViewModel.UsageLimit.Value < gap)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(EditCouponViewModel.UsageLimit) , localizer["errorInvalidUsageLimit"].Value }
                };

                    return new JsonResult(response);
                }

                remainingUsage = coupon.RemainingUsage + (EditCouponViewModel.UsageLimit.Value - coupon.UsageLimit.Value);
            }
            else
            {
                remainingUsage = null;
            }

            List<ObjectId> targetedStores = EditCouponViewModel.TargetStores?.Select(s => new ObjectId(s)).ToList();

            if (targetedStores?.Any() == true)
            {
                FilterDefinition<Store> storesFilter = Builders<Store>.Filter.In(s => s.Id, targetedStores);

                long count = await storesRepository.CountAsync(storesFilter);

                if (count < EditCouponViewModel.TargetStores.Count)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { "errorInvalidStoreId" , localizer["errorInvalidStoreId"].Value }
                };

                    return new JsonResult(response);
                }
            }

            var update = Builders<Coupon>.Update
                .Set(c => c.SerialNumber, EditCouponViewModel.SerialNumber)
                .Set(c => c.DiscountType, EditCouponViewModel.DiscountType)
                .Set(c => c.AmountType, EditCouponViewModel.AmountType)
                .Set(c => c.Amount, EditCouponViewModel.Amount)
                .Set(c => c.UsageLimit, EditCouponViewModel.UsageLimit)
                .Set(c => c.RemainingUsage, remainingUsage)
                .Set(c => c.PurchaseAmount, EditCouponViewModel.PurchaseAmount)
                .Set(c => c.IsCashback, EditCouponViewModel.IsCashback)
                .Set(c => c.IsForNewClients, EditCouponViewModel.IsForNewClients)
                .Set(c => c.BeginningDate, EditCouponViewModel.BeginningDate != null ? DateTime.SpecifyKind(EditCouponViewModel.BeginningDate.Value, DateTimeKind.Utc) : null)
                .Set(c => c.ExpirationDate, EditCouponViewModel.ExpirationDate != null ? DateTime.SpecifyKind(EditCouponViewModel.ExpirationDate.Value, DateTimeKind.Utc) : null)
                .Set(c => c.TargetStores, targetedStores)
                .Set(c => c.IsActive, EditCouponViewModel.IsActive);

            DatabaseOperationResult operationResult = await repository.UpdateOneAsync(filter, update);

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

                if (innerException.IndexOf(Coupon.SerialNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditCouponViewModel.SerialNumber), localizer["errorDuplicateCouponSerialNumber"].Value);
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
            [FromServices] IDeletionTransactionalRepository deletionRepository)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorCouponNotFound"],
                TargetArea = "Admins",
                TargetPage = "Coupons"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId couponId = new ObjectId(Id);

            FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq("_id", couponId);

            bool doesExist = await repository.CountAsync(filter) > 0;

            if (!doesExist)
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            DatabaseOperationResult operationResult = await deletionRepository.DeleteAsync<Coupon>(filter);

            if (operationResult.Result)
            {
                return RedirectToPage("/Coupons", new { area = "Admins" });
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
    }
}
