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
    public class ClientsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<ClientSupportTicketCategory> categoriesRepository;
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

        [FromQuery(Name = "clientId")]
        public string ClientId { get; set; } = "";

        public PagingViewModel<SupportChatViewModel> ViewModel { get; set; }

        [BindProperty]
        public AddSupportTicketViewModel AddSupportTicketViewModel { get; set; }

        public List<ClientSupportTicketCategory> Categories { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public ClientsModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<ClientSupportTicketCategory> categoriesRepository,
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
                Id = new ObjectId(claims.FindFirst(Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Parameters.PhotoUrl).Value,
            };
        }

        public async Task<IActionResult> OnGet()
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.ClientsTechnicalSupportPermission);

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
                .GetClientsSupportTickets(CurrentPage, PageSize, TicketsStatus, Search, ClientId);

            ViewModel = new PagingViewModel<SupportChatViewModel>()
            {
                Items = results.documents,
                PagedItems = new StaticPagedList<SupportChatViewModel>(results.documents, CurrentPage, PageSize, (int)results.count),
                Count = (int)results.count
            };

            return Page();
        }

        public async Task<JsonResult> OnPost([FromServices] IServiceProvider serviceProvider,
            [FromServices] IDatabaseRepository<Client> clientsRepository,
            [FromServices] IEncryptionService encryptionService,
            [FromServices] IDatabaseRepository<ClientSupportTicket> clientSupportTicketsRepository,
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

            ObjectId clientId = new ObjectId(AddSupportTicketViewModel.UserId);

            FilterDefinition<Client> clientFilter = Builders<Client>.Filter.Eq(c => c.Id, clientId);

            ProjectionDefinition<Client, AccountNotificationInfo> clientProjection = Builders<Client>.Projection.As<AccountNotificationInfo>();

            AccountNotificationInfo client = await clientsRepository.GetOneAsAsync(clientFilter, clientProjection);

            if (client == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string>
                {
                    { nameof(AddSupportTicketViewModel.UserId) , localizer["errorAccountNotFound"] }
                };

                return new JsonResult(response);

            }

            ObjectId categoryId = new ObjectId(AddSupportTicketViewModel.SupportTicketCategoryId);

            FilterDefinition<ClientSupportTicketCategory> categoryFilter = Builders<ClientSupportTicketCategory>.Filter.Eq(cs => cs.Id, categoryId);

            ClientSupportTicketCategory category = await categoriesRepository.GetOneAsync(categoryFilter);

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

            ClientSupportTicketSubcategory subcategory = category.Subcategories.FirstOrDefault(sc => sc.Id == subcategoryId);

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

            ClientSupportTicket supportTicket = new ClientSupportTicket()
            {
                ClientId = client.Id,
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
                Messages = new List<ClientSupportChatMessage>(),
                CreatedAt = now,
                UpdatedAt = now
            };

            DatabaseOperationResult operationResult = await clientSupportTicketsRepository.InsertOneAsync(supportTicket);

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
                { Notifications.Event, Notifications.ClientNewSupportTicketEvent },
                { Notifications.Data, supportTicket.Id.ToString() },
                { Notifications.Uid, client.Uid.ToString() }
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

            BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToClient(client.Id, appNotification));

            if (client.EnableNotifications && !string.IsNullOrWhiteSpace(client.Token))
            {
                NotificationPayload notificationPayload;

                if (client.Language == Application.EnglishLanguage)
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

                BackgroundJob.Enqueue(() => notificationService.NotifyClientAsync(notificationPayload, dataPayload, client.Token, null));
            }

            response.Result = true;
            response.Url = Url.Page("/TechnicalSupport/ClientSupportChat", new { id = supportTicket.Id });

            return new JsonResult(response);
        }

        public async Task<JsonResult> OnGetClients([FromServices] IDatabaseRepository<Client> clientsRepository,
            string search, int page = 1, int pageSize = 50)
        {
            Expression<Func<Client, bool>> clientsFilter;

            if (string.IsNullOrWhiteSpace(search))
            {
                clientsFilter = c => c.EnableNotifications;
            }
            else
            {
                clientsFilter = c => c.EnableNotifications && (c.Name.Contains(search) || c.MobileNumber.Contains(search)
                    || c.Email.Contains(search));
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
    }
}
