using Hangfire;
using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Shared.TechnicalSupport;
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
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Admins.Pages.TechnicalSupport
{
    public class CaptainsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<CaptainSupportTicketCategory> categoriesRepository;
        private readonly ISupportChatsRepository supportChatsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "search")]
        public string Search { get; set; } = "";

        [FromQuery(Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; } = 10;

        [FromQuery(Name = "ticketsStatus")]
        public string TicketsStatus { get; set; } = "";

        [FromQuery(Name = "captainId")]
        public string CaptainId { get; set; } = "";

        public PagingViewModel<SupportChatViewModel> ViewModel { get; set; }

        [BindProperty]
        public AddSupportTicketViewModel AddSupportTicketViewModel { get; set; }

        public List<CaptainSupportTicketCategory> Categories { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public CaptainsModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<CaptainSupportTicketCategory> categoriesRepository,
            ISupportChatsRepository supportChatsRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.categoriesRepository = categoriesRepository;
            this.supportChatsRepository = supportChatsRepository;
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

            bool? isAuthorized = Admin?.IsAuthorized(Admin.CaptainsTechnicalSupportPermission);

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

            Categories = await categoriesRepository.GetAllAsync();

            (long count, IReadOnlyList<SupportChatViewModel> documents) results = await supportChatsRepository
                .GetCaptainsSupportTickets(CurrentPage, PageSize, TicketsStatus, Search, CaptainId);

            ViewModel = new PagingViewModel<SupportChatViewModel>()
            {
                Items = results.documents,
                PagedItems = new StaticPagedList<SupportChatViewModel>(results.documents, CurrentPage, PageSize, (int)results.count),
                Count = (int)results.count
            };

            return Page();
        }

        public async Task<JsonResult> OnPost([FromServices] IServiceProvider serviceProvider,
            [FromServices] IDatabaseRepository<Captain> captainsRepository,
            [FromServices] IEncryptionService encryptionService,
            [FromServices] IDatabaseRepository<CaptainSupportTicket> captainSupportTicketsRepository,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer,
            [FromServices] INotificationStorageService notificationStorage,
            [FromServices] INotificationService notificationService)
        {
            var validationContext = new ValidationContext(AddSupportTicketViewModel, serviceProvider, null);

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            ContentResponse response = new ContentResponse();

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId captainId = new ObjectId(AddSupportTicketViewModel.UserId);

            FilterDefinition<Captain> captainFilter = Builders<Captain>.Filter.Eq(c => c.Id, captainId);

            ProjectionDefinition<Captain, AccountNotificationInfo> captainProjection = Builders<Captain>.Projection.As<AccountNotificationInfo>();

            AccountNotificationInfo captain = await captainsRepository.GetOneAsAsync(captainFilter, captainProjection);

            if (captain == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string>
                {
                    { nameof(AddSupportTicketViewModel.UserId) , localizer["errorAccountNotFound"] }
                };

                return new JsonResult(response);

            }

            ObjectId categoryId = new ObjectId(AddSupportTicketViewModel.SupportTicketCategoryId);

            FilterDefinition<CaptainSupportTicketCategory> categoryFilter = Builders<CaptainSupportTicketCategory>.Filter.Eq(cs => cs.Id, categoryId);

            CaptainSupportTicketCategory category = await categoriesRepository.GetOneAsync(categoryFilter);

            if (category == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string>
                {
                    { nameof(AddSupportTicketViewModel.SupportTicketCategoryId) , localizer["errorCategoryNotFound"] }
                };

                return new JsonResult(response);
            }

            ObjectId subcategoryId = new ObjectId(AddSupportTicketViewModel.SupportTicketSubcategoryId);

            CaptainSupportTicketSubcategory subcategory = category.Subcategories.FirstOrDefault(sc => sc.Id == subcategoryId);

            if (subcategory == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string>
                {
                    { nameof(AddSupportTicketViewModel.SupportTicketSubcategoryId) , localizer["errorSubcategoryNotFound"] }
                };

                return new JsonResult(response);
            }

            DateTime now = DateTime.UtcNow;

            CaptainSupportTicket supportTicket = new CaptainSupportTicket()
            {
                CaptainId = captain.Id,
                SerialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant(),
                Category = new SupportTicketCategorySummary()
                {
                    Id = category.Id,
                    ArabicName = category.ArabicName,
                    EnglishName = category.EnglishName
                },
                Subcategory = new SupportTicketSubcategorySummary()
                {
                    Id = subcategory.Id,
                    ArabicName = subcategory.ArabicName,
                    EnglishName = subcategory.EnglishName
                },
                Status = SupportTicketStatus.Processing,
                Messages = new List<CaptainSupportChatMessage>(),
                CreatedAt = now,
                UpdatedAt = now
            };

            DatabaseOperationResult operationResult = await captainSupportTicketsRepository.InsertOneAsync(supportTicket);

            if (!operationResult.Result)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string>
                {
                    { "errorGeneral" , localizer["errorGeneral"] }
                };

                return new JsonResult(response);
            }

            Dictionary<string, string> dataPayload = new Dictionary<string, string>
            {
                { Notifications.Event, Notifications.CaptainNewSupportTicketEvent },
                { Notifications.Uid, captain.Uid.ToString() }
            };

            AppNotification appNotification = new AppNotification()
            {
                ArabicTitle = backgroundServicesLocalizer["appName"],
                EnglishTitle = backgroundServicesLocalizer["appName"],
                ArabicMessage = string.Format(backgroundServicesLocalizer["newSupportTicketAr"], supportTicket.SerialNumber),
                EnglishMessage = string.Format(backgroundServicesLocalizer["newSupportTicketEn"], supportTicket.SerialNumber),
                Link = null,
                Data = dataPayload,
                IsRead = false,
                Time = now
            };

            BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(captain.Id, appNotification));

            if (captain.EnableNotifications && !string.IsNullOrWhiteSpace(captain.Token))
            {
                NotificationPayload notificationPayload;

                if (captain.Language == Application.EnglishLanguage)
                {
                    notificationPayload = new NotificationPayload()
                    {
                        Title = appNotification.EnglishTitle,
                        Body = appNotification.EnglishMessage,
                        Sound = Notifications.SoundFileName,
                    };
                }
                else
                {
                    notificationPayload = new NotificationPayload()
                    {
                        Title = appNotification.ArabicTitle,
                        Body = appNotification.ArabicMessage,
                        Sound = Notifications.SoundFileName,
                    };
                }

                BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(notificationPayload, dataPayload, captain.Token, null, null));
            }

            response.Result = true;
            response.Url = Url.Page("/TechnicalSupport/CaptainSupportChat", new { supportTicket.Id });

            return new JsonResult(response);
        }

        public async Task<JsonResult> OnGetCaptains([FromServices] IDatabaseRepository<Captain> captainsRepository,
            string search, int page = 1, int pageSize = 50)
        {
            Expression<Func<Captain, bool>> captainsFilter;

            if (string.IsNullOrWhiteSpace(search))
            {
                captainsFilter = c => c.EnableNotifications;
            }
            else
            {
                captainsFilter = c => c.EnableNotifications && (c.Name.Contains(search) || c.MobileNumber.Contains(search)
                    || c.Email.Contains(search));
            }

            ProjectionDefinition<Captain, UserInfo> projection = Builders<Captain>.Projection.As<UserInfo>();

            (long count, IReadOnlyList<UserInfo> documents) captains = await captainsRepository
                .GetManyAsync(page, pageSize, captainsFilter, projection);

            double pagesCount = captains.count / pageSize;

            bool more = page < Math.Ceiling(pagesCount);

            PaginationModel model = new PaginationModel()
            {
                Results = captains.documents.Select(c => new UserPaginationItem()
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
    }
}
