using Hangfire;
using HumHum.Backend.Areas.Captains;
using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Shared.TechnicalSupport;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Admins.Pages.TechnicalSupport
{
    public class CaptainSupportChatModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly ISupportChatsRepository repository;
        private readonly IStringLocalizer<SharedResource> localizer;
        public GeoConfiguration GeoConfiguration { get; set; }

        [FromQuery(Name = "id")]
        public string Id { get; set; } = "";

        public SupportChatViewModel ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public List<Admin> Admins { get; set; }

        public CaptainSupportChatModel(IDatabaseRepository<Admin> adminsRepository,
            ISupportChatsRepository repository, IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext, IOptions<GeoConfiguration> geoConfiguration)
        {
            this.adminsRepository = adminsRepository;
            this.repository = repository;
            this.localizer = localizer;

            GeoConfiguration = geoConfiguration.Value;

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

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/TechnicalSupport/Captains", new { area = "Admins" });
            }

            Admins = await adminsRepository.GetAllAsync();

            ObjectId supportTicketId = new ObjectId(Id);

            ViewModel = await repository.GetCaptainSupportChat(supportTicketId);

            if (ViewModel == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorChatNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "TechnicalSupport/Captains"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            return Page();
        }

        public async Task<IActionResult> OnPostSendChatImage([FromForm] string Id,
            [FromForm] IFormFile MessageImage,
            [FromServices] IDatabaseRepository<CaptainSupportTicket> supportRepository,
            [FromServices] IServiceProvider serviceProvider,
            [FromServices] ILogger<CaptainSupportChatModel> logger)
        {
            ContentResponse response = new ContentResponse();

            if (!ObjectId.TryParse(Id, out ObjectId supportTicketObjectId))
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string>()
                {
                    { "errorChatNotFound", localizer["errorChatNotFound"] }
                };

                return new JsonResult(response);
            }

            if (MessageImage == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string>()
                {
                    { "errorImageRequired", localizer["errorImageRequired"] }
                };

                return new JsonResult(response);
            }

            Expression<Func<CaptainSupportTicket, bool>> filter = c => c.Id == supportTicketObjectId;

            var projection = Builders<CaptainSupportTicket>.Projection.Exclude(ct => ct.Messages);

            CaptainSupportTicket supportTicket = await supportRepository.GetOneAsync(filter, projection);

            if (supportTicket == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string>()
                {
                    { "errorChatNotFound", localizer["errorChatNotFound"] }
                };

                return new JsonResult(response);
            }

            if (supportTicket.Status == SupportTicketStatus.Processed)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string>()
                {
                    { "errorClosedTicket", localizer["errorClosedTicket"] }
                };

                return new JsonResult(response);
            }

            ObjectId messageId = ObjectId.GenerateNewId();

            IFilesService filesService = serviceProvider.GetService<IFilesService>();

            string fileName = filesService.CreateFileName(messageId.ToString(), MessageImage);

            IStorageService storageService = serviceProvider.GetService<IStorageService>();

            (bool result, string url) uploadResult = await storageService
                .StoreFileAsync(storageService.GetConfiguration().SupportChatContainer, fileName, MessageImage);

            if (!uploadResult.result)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string>()
                {
                    { "errorUploadImage", localizer["errorUploadImage"] }
                };

                return new JsonResult(response);
            }

            CaptainSupportChatMessage chatMessage = new CaptainSupportChatMessage()
            {
                Id = messageId,
                UserId = LoggedInAdmin.Id,
                AccountType = SupportChatAccountType.Admin,
                Message = uploadResult.url,
                MessageType = MessageType.Image,
                SendTime = DateTime.UtcNow
            };

            UpdateDefinition<CaptainSupportTicket> supportChatUpdate = Builders<CaptainSupportTicket>.Update
                .Push(cs => cs.Messages, chatMessage)
                .Set(cs => cs.Status, SupportTicketStatus.Processing)
                .Set(cs => cs.UpdatedAt, DateTime.UtcNow);

            filter = c => c.Id == supportTicketObjectId && c.Status == SupportTicketStatus.Processing;

            DatabaseOperationResult operationResult = await supportRepository.UpdateOneAsync(filter, supportChatUpdate);

            if (operationResult.Result != true || operationResult.IsModified != true)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string>()
                {
                    { "errorGeneral", localizer["errorGeneral"] }
                };
                return new JsonResult(response);
            }

            await ChatHubUtils.TryNotifyUser<CaptainsSupportChatHub, CaptainSupportChatMessage>(supportTicket.CaptainId.ToString(), chatMessage, serviceProvider, logger);

            Expression<Func<Captain, bool>> captainFilter = c => c.Id == supportTicket.CaptainId;

            ProjectionDefinition<Captain> captainProjection = Builders<Captain>.Projection
                .Include(c => c.Token)
                .Include(c => c.Language)
                .Include(c => c.EnableNotifications);

            var captainsRepository = serviceProvider.GetService<IDatabaseRepository<Captain>>();

            Captain captain = await captainsRepository.GetOneAsync(captainFilter, captainProjection);

            if (captain?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.CaptainNewSupportChatMessageEvent },
                    { Notifications.Data, await JsonConvertUtils.SerializeAsync(chatMessage) }
                };

                var backgroundServiceLocalizer = serviceProvider.GetService<IStringLocalizer<BackgroundServicesResources>>();

                AppNotification appNotification = new AppNotification()
                {
                    ArabicTitle = backgroundServiceLocalizer["appName"],
                    EnglishTitle = backgroundServiceLocalizer["appName"],
                    ArabicMessage = backgroundServiceLocalizer["newTechnicalSupportMessageAr"],
                    EnglishMessage = backgroundServiceLocalizer["newTechnicalSupportMessageEn"],
                    Link = null,
                    Data = dataPayload,
                    IsRead = false,
                    Time = DateTime.UtcNow
                };

                var notificationStorage = serviceProvider.GetService<INotificationStorageService>();

                BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(captain.Id, appNotification));

                if (!string.IsNullOrWhiteSpace(captain?.Token))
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

                    var notificationService = serviceProvider.GetService<INotificationService>();

                    BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(notificationPayload, dataPayload, captain.Token, null, null));
                }
            }

            response.Result = true;

            return new JsonResult(response);
        }

        public async Task<IActionResult> OnGetCloseTicket(string id, [FromServices] IDatabaseRepository<CaptainSupportTicket> supportRepository, [FromServices] IDatabaseRepository<Captain> captainsRepository,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer,
            [FromServices] INotificationStorageService notificationStorage,
            [FromServices] INotificationService notificationService
            )
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorChatNotFound"],
                TargetArea = "Admins",
                TargetPage = "TechnicalSupport/Captains"
            };

            if (!ObjectId.TryParse(id, out ObjectId supportTicketObjectId))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            Expression<Func<CaptainSupportTicket, bool>> filter = c => c.Id == supportTicketObjectId;

            var projection = Builders<CaptainSupportTicket>.Projection.Exclude(ct => ct.Messages);

            CaptainSupportTicket supportTicket = await supportRepository.GetOneAsync(filter, projection);

            if (supportTicket == null)
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            var update = Builders<CaptainSupportTicket>.Update.Set(cs => cs.Status, SupportTicketStatus.Processed);

            DatabaseOperationResult operationResult = await supportRepository.UpdateOneAsync(filter, update);

            if (operationResult.Result)
            {
                FilterDefinition<Captain> captainFilter = Builders<Captain>.Filter.Eq(c => c.Id, supportTicket.CaptainId);

                ProjectionDefinition<Captain, AccountNotificationInfo> captainProjection = Builders<Captain>.Projection.As<AccountNotificationInfo>();

                AccountNotificationInfo captainInfo = await captainsRepository.GetOneAsAsync(captainFilter, captainProjection);

                if (captainInfo.EnableNotifications)
                {
                    Dictionary<string, string> dataPayload = new Dictionary<string, string>
                    {
                        { Notifications.Event, Notifications.CaptainSupportTicketWasClosed },
                        { Notifications.Uid, captainInfo.Uid.ToString() }
                    };

                    AppNotification appNotification = new AppNotification()
                    {
                        ArabicTitle = backgroundServicesLocalizer["appName"],
                        EnglishTitle = backgroundServicesLocalizer["appName"],
                        ArabicMessage = backgroundServicesLocalizer["supportTicketWasClosedAr"],
                        EnglishMessage = backgroundServicesLocalizer["supportTicketWasClosedEn"],
                        Link = null,
                        Data = dataPayload,
                        IsRead = false,
                        Time = DateTime.UtcNow
                    };

                    BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(captainInfo.Id, appNotification));

                    if (!string.IsNullOrWhiteSpace(captainInfo?.Token))
                    {
                        NotificationPayload notificationPayload;

                        if (captainInfo.Language == Application.EnglishLanguage)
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

                        BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(notificationPayload, dataPayload, captainInfo.Token, null, null));
                    }
                }

                return RedirectToPage("/TechnicalSupport/Captains", new { area = "Admins" });
            }
            else
            {
                messageModel.Message = localizer["errorGeneral"];

                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
