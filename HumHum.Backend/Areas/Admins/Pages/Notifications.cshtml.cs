using Hangfire;
using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Security.Claims;
using System.Threading.Tasks;
using X.PagedList;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Admins.Pages
{
    public class NotificationsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "search")]
        public string Search { get; set; } = "";

        [FromQuery(Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; } = 10;

        [BindProperty]
        public NotificationsViewModel ViewModel { get; set; }

        [BindProperty]
        public AdminNotification ShowViewModel { get; set; }

        public PagingViewModel<AdminNotification> AdminsNotifications { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public NotificationsModel(IDatabaseRepository<Admin> adminsRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.localizer = localizer;

            var claims = httpContext.HttpContext.User;

            LoggedInAdmin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Const.Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Parameters.PhotoUrl).Value,
            };
        }

        public async Task<IActionResult> OnGet([FromServices] IDatabaseRepository<AdminNotification> adminsNotifications)
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.NotificationsPermission);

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

            FilterDefinition<AdminNotification> adminsNotificationsFilter;

            if (string.IsNullOrWhiteSpace(Search))
            {
                adminsNotificationsFilter = Builders<AdminNotification>.Filter.Empty;
            }
            else
            {
                adminsNotificationsFilter = Builders<AdminNotification>.Filter.Where(s => s.AdminInfo.Name.Contains(Search)
                    || s.AdminInfo.MobileNumber.Contains(Search) || s.ArabicTitle.Contains(Search)
                    || s.EnglishTitle.Contains(Search) || s.ArabicMessage.Contains(Search)
                    || s.EnglishMessage.Contains(Search) || s.ArabicHtmlContent.Contains(Search)
                    || s.EnglishHtmlContent.Contains(Search));
            }

            (long count, IReadOnlyList<AdminNotification> documents) results = await adminsNotifications
                .GetManyAsync<AdminNotification>(CurrentPage, PageSize, adminsNotificationsFilter, null);

            AdminsNotifications = new PagingViewModel<AdminNotification>()
            {
                Items = results.documents,
                PagedItems = new StaticPagedList<AdminNotification>(results.documents, CurrentPage, PageSize, (int)results.count),
                Count = (int)results.count
            };

            return Page();
        }

        public async Task<JsonResult> OnPost([FromServices] IServiceProvider serviceProvider,
            [FromServices] INotificationService notificationService,
            [FromServices] INotificationStorageService notificationStorage,
            [FromServices] IDatabaseRepository<Captain> captainsRepository,
            [FromServices] IDatabaseRepository<Client> clientsRepository)
        {
            var validationContext = new ValidationContext(ViewModel, serviceProvider, null);

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            ContentResponse response = new ContentResponse();

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            Expression<Func<Admin, bool>> adminFilter = a => a.Id == LoggedInAdmin.Id;

            Admin admin = await adminsRepository.GetOneAsync(adminFilter);

            PasswordHasher<Admin> passwordHasher = new PasswordHasher<Admin>();

            PasswordVerificationResult hashingResult = await Task.Run(() =>
                passwordHasher.VerifyHashedPassword(admin, admin.Password, ViewModel.AdminPassword));

            if (hashingResult == PasswordVerificationResult.Failed)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { nameof(ViewModel.AdminPassword) , localizer["errorIncorrectAdminPassword"].Value }
                };

                return new JsonResult(response);
            }
            else if (hashingResult == PasswordVerificationResult.SuccessRehashNeeded)
            {
                string rehashedPassword = await Task.Run(() => passwordHasher.HashPassword(admin, ViewModel.AdminPassword));

                var update = Builders<Admin>.Update.Set(a => a.Password, rehashedPassword);

                await adminsRepository.UpdateOneAsync(adminFilter, update);
            }

            Uri uri = string.IsNullOrWhiteSpace(ViewModel.Link) ? null : new UriBuilder(ViewModel.Link) { Scheme = Uri.UriSchemeHttps }.Uri;

            NotificationPayload arabicNotificationPayload = new NotificationPayload()
            {
                Title = ViewModel.ArabicTitle,
                Body = ViewModel.ArabicMessage,
                Sound = Notifications.SoundFileName
            };

            NotificationPayload englishNotificationPayload = new NotificationPayload()
            {
                Title = ViewModel.EnglishTitle,
                Body = ViewModel.EnglishMessage,
                Sound = Notifications.SoundFileName
            };

            Dictionary<string, string> dataPayload;

            if (uri != null)
            {
                dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Link, uri.AbsoluteUri }
                };
            }
            else
            {
                dataPayload = new Dictionary<string, string>();
            }

            string notificationTemplate;

            bool hasArabicHtml = !string.IsNullOrWhiteSpace(ViewModel.ArabicHtmlContent);

            bool hasEnglishHtml = !string.IsNullOrWhiteSpace(ViewModel.EnglishHtmlContent);

            if (hasArabicHtml || hasEnglishHtml)
            {
                using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("HumHum.Backend.Resources.NotificationTemplate.html");

                using StreamReader read = new StreamReader(stream);

                notificationTemplate = await read.ReadToEndAsync();
            }
            else
            {
                notificationTemplate = null;
            }

            string arabicHtmlContent;

            if (hasArabicHtml)
            {
                arabicHtmlContent = string.Format(CultureInfo.InvariantCulture, notificationTemplate, "rtl", ViewModel.ArabicHtmlContent);
            }
            else
            {
                arabicHtmlContent = null;
            }

            string englishHtmlContent;

            if (hasEnglishHtml)
            {
                englishHtmlContent = string.Format(CultureInfo.InvariantCulture, notificationTemplate, "ltr", ViewModel.EnglishHtmlContent);
            }
            else
            {
                englishHtmlContent = null;
            }

            AppNotification appNotification = new AppNotification()
            {
                ArabicTitle = arabicNotificationPayload.Title,
                EnglishTitle = englishNotificationPayload.Title,
                ArabicMessage = arabicNotificationPayload.Body,
                EnglishMessage = englishNotificationPayload.Body,
                ArabicHtmlContent = arabicHtmlContent,
                EnglishHtmlContent = englishHtmlContent,
                Link = uri?.AbsoluteUri,
                Data = dataPayload,
                ExpirationDate = DateTime.SpecifyKind(ViewModel.ExpirationDate, DateTimeKind.Utc),
                IsRead = false,
                Time = DateTime.UtcNow,

            };

            UserInfo adminInfo = new UserInfo()
            {
                Id = admin.Id,
                Name = admin.Name,
                MobileNumber = admin.MobileNumber,
                ProfilePhoto = admin.ProfilePhoto,
            };

            BackgroundJob.Enqueue(() => notificationStorage.AddAdminNotification(adminInfo, ViewModel.NotificationType, appNotification, ViewModel.TargetedCaptains, ViewModel.TargetedClients));

            switch (ViewModel.NotificationType)
            {
                case NotificationType.All:
                    dataPayload[Notifications.Event] = Notifications.NotifyAllEvent;

                    BackgroundJob.Enqueue(() => notificationStorage.AddNotificationsToAllUsers(appNotification));

                    BackgroundJob.Enqueue(() => notificationService.NotifyAllAsync(Notifications.AllUsersArabicTopic, arabicNotificationPayload, dataPayload, 300));

                    BackgroundJob.Enqueue(() => notificationService.NotifyAllAsync(Notifications.AllUsersEnglishTopic, englishNotificationPayload, dataPayload, 300));
                    break;
                case NotificationType.AllCaptains:
                    dataPayload[Notifications.Event] = Notifications.NotifyAllCaptainsEvent;

                    BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToAllCaptains(appNotification));

                    BackgroundJob.Enqueue(() => notificationService.NotifyAllCaptainsAsync(Notifications.AllCaptainsArabicTopic, arabicNotificationPayload, dataPayload, 300));

                    BackgroundJob.Enqueue(() => notificationService.NotifyAllCaptainsAsync(Notifications.AllCaptainsEnglishTopic, englishNotificationPayload, dataPayload, 300));
                    break;
                case NotificationType.AllClients:
                    dataPayload[Notifications.Event] = Notifications.NotifyAllClientsEvent;

                    BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToAllClients(appNotification));

                    BackgroundJob.Enqueue(() => notificationService.NotifyAllClientsAsync(Notifications.AllClientsArabicTopic, arabicNotificationPayload, dataPayload, 300));

                    BackgroundJob.Enqueue(() => notificationService.NotifyAllClientsAsync(Notifications.AllClientsEnglishTopic, englishNotificationPayload, dataPayload, 300));
                    break;
                case NotificationType.SpecificCaptains:
                    dataPayload[Notifications.Event] = Notifications.NotifyCaptainsEvent;

                    List<ObjectId> captainsIds = ViewModel.TargetedCaptains.Select(c => new ObjectId(c)).ToList();

                    FilterDefinition<Captain> captainsFilter = Builders<Captain>.Filter.Eq(c => c.EnableNotifications, true)
                        & Builders<Captain>.Filter.In(c => c.Id, captainsIds);

                    ProjectionDefinition<Captain> captainsProjection = Builders<Captain>.Projection
                        .Include(c => c.Id)
                        .Include(c => c.Token)
                        .Include(c => c.Language)
                        .Include(c => c.EnableNotifications);

                    List<Captain> captains = await captainsRepository.GetManyAsync(captainsFilter, captainsProjection);

                    if (captains.Count < ViewModel.TargetedCaptains.Count)
                    {
                        response.Result = false;
                        response.Errors = new Dictionary<string, string> {
                            { nameof(ViewModel.TargetedCaptains) , localizer["errorInvalidCaptainId"].Value }
                        };

                        return new JsonResult(response);
                    }

                    BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptains(captainsIds, appNotification));

                    List<string> captainsArabicTokens = new List<string>();
                    List<string> captainsEnglishTokens = new List<string>();

                    foreach (Captain c in captains)
                    {
                        if (string.IsNullOrWhiteSpace(c.Token))
                        {
                            continue;
                        }

                        if (c.Language == Application.EnglishLanguage)
                        {
                            captainsEnglishTokens.Add(c.Token);
                        }
                        else
                        {
                            captainsArabicTokens.Add(c.Token);
                        }
                    }

                    BackgroundJob.Enqueue(() => notificationService.NotifyCaptainsAsync(arabicNotificationPayload, dataPayload, captainsArabicTokens, null, 300));
                    BackgroundJob.Enqueue(() => notificationService.NotifyCaptainsAsync(englishNotificationPayload, dataPayload, captainsEnglishTokens, null, 300));
                    break;
                case NotificationType.SpecificClients:
                    dataPayload[Notifications.Event] = Notifications.NotifyClientsEvent;

                    List<ObjectId> clientsIds = ViewModel.TargetedClients.Select(c => new ObjectId(c)).ToList();

                    FilterDefinition<Client> clientsFilter = Builders<Client>.Filter.Eq(c => c.EnableNotifications, true)
                        & Builders<Client>.Filter.In(c => c.Id, clientsIds);

                    ProjectionDefinition<Client> clientsProjection = Builders<Client>.Projection
                        .Include(c => c.Id)
                        .Include(c => c.Token)
                        .Include(c => c.Language)
                        .Include(c => c.EnableNotifications);

                    List<Client> clients = await clientsRepository.GetManyAsync(clientsFilter, clientsProjection);

                    if (clients.Count < ViewModel.TargetedClients.Count)
                    {
                        response.Result = false;
                        response.Errors = new Dictionary<string, string> {
                            { nameof(ViewModel.TargetedClients) , localizer["errorInvalidClientId"].Value }
                        };

                        return new JsonResult(response);
                    }

                    BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToClients(clientsIds, appNotification));

                    List<string> clientsArabicTokens = new List<string>();
                    List<string> clientsEnglishTokens = new List<string>();

                    foreach (Client c in clients)
                    {
                        if (string.IsNullOrWhiteSpace(c.Token))
                        {
                            continue;
                        }

                        if (c.Language == Application.EnglishLanguage)
                        {
                            clientsEnglishTokens.Add(c.Token);
                        }
                        else
                        {
                            clientsArabicTokens.Add(c.Token);
                        }
                    }

                    BackgroundJob.Enqueue(() => notificationService.NotifyClientsAsync(arabicNotificationPayload, dataPayload, clientsArabicTokens, 300));
                    BackgroundJob.Enqueue(() => notificationService.NotifyClientsAsync(englishNotificationPayload, dataPayload, clientsEnglishTokens, 300));
                    break;
            }

            response.Result = true;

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
                    || c.Email.Contains(search) || c.IdNumber.Contains(search) || c.VehicleNumber.Contains(search) || c.LicensePlateLetters.Contains(Search) || c.LicensePlateNumbers.Contains(Search));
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

        public async Task<JsonResult> OnGetSelectedCaptains([FromServices] IDatabaseRepository<Captain> captainsRepository,
            [FromQuery] string selectedCaptains)
        {
            List<ObjectId> selectedCaptainsIds = await JsonConvertUtils.DeserializeAsync<List<ObjectId>>(selectedCaptains)
                ?? new List<ObjectId>();

            FilterDefinition<Captain> captainsFilter = Builders<Captain>.Filter.In(c => c.Id, selectedCaptainsIds);

            ProjectionDefinition<Captain, UserInfo> projection = Builders<Captain>.Projection.As<UserInfo>();

            List<UserInfo> captainsInfo = await captainsRepository.GetManyAsAsync(captainsFilter, projection);

            IEnumerable<UserPaginationItem> captains = captainsInfo.Select(c => new UserPaginationItem()
            {
                Id = c.Id,
                Text = $"{c.Name} - {c.MobileNumber}"
            });

            return new JsonResult(captains);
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
