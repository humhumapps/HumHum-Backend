using Hangfire;
using HumHum.Backend.Areas.Clients;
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
    public class ClientSupportChatModel : PageModel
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

        public ClientSupportChatModel(IDatabaseRepository<Admin> adminsRepository,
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

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/TechnicalSupport/Clients", new { area = "Admins" });
            }

            Admins = await adminsRepository.GetAllAsync();

            ObjectId supportTicketId = new ObjectId(Id);

            ViewModel = await repository.GetClientSupportChat(supportTicketId);

            if (ViewModel == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorChatNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "TechnicalSupport/Clients"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            return Page();
        }

        public async Task<IActionResult> OnPostSendChatImage([FromForm] string Id,
            [FromForm] IFormFile MessageImage,
            [FromServices] IDatabaseRepository<ClientSupportTicket> supportRepository,
            [FromServices] IServiceProvider serviceProvider,
            [FromServices] ILogger<ClientSupportChatModel> logger)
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

            Expression<Func<ClientSupportTicket, bool>> filter = c => c.Id == supportTicketObjectId;

            var projection = Builders<ClientSupportTicket>.Projection.Exclude(ct => ct.Messages);

            ClientSupportTicket supportTicket = await supportRepository.GetOneAsync(filter, projection);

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

            ClientSupportChatMessage chatMessage = new ClientSupportChatMessage()
            {
                Id = messageId,
                UserId = LoggedInAdmin.Id,
                TicketId = supportTicket.Id,
                AccountType = SupportChatAccountType.Admin,
                Message = uploadResult.url,
                MessageType = MessageType.Image,
                SendTime = DateTime.UtcNow
            };

            UpdateDefinition<ClientSupportTicket> supportChatUpdate = Builders<ClientSupportTicket>.Update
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

            await ChatHubUtils.TryNotifyUser<ClientsSupportChatHub, ClientSupportChatMessage>(supportTicket.ClientId.ToString(), chatMessage, serviceProvider, logger);

            Expression<Func<Client, bool>> clientFilter = c => c.Id == supportTicket.ClientId;

            ProjectionDefinition<Client> clientProjection = Builders<Client>.Projection
                .Include(c => c.Token)
                .Include(c => c.Language)
                .Include(c => c.EnableNotifications);

            var clientsRepository = serviceProvider.GetService<IDatabaseRepository<Client>>();

            Client client = await clientsRepository.GetOneAsync(clientFilter, clientProjection);

            if (client?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.ClientNewSupportChatMessageEvent },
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

                BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToClient(client.Id, appNotification));

                if (!string.IsNullOrWhiteSpace(client?.Token))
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

                    var notificationService = serviceProvider.GetService<INotificationService>();

                    BackgroundJob.Enqueue(() => notificationService.NotifyClientAsync(notificationPayload, dataPayload, client.Token, null));
                }
            }

            response.Result = true;

            return new JsonResult(response);
        }

        public async Task<IActionResult> OnGetCloseTicket(string id, [FromServices] IDatabaseRepository<ClientSupportTicket> supportRepository,
            [FromServices] IDatabaseRepository<Client> clientsRepository,
            [FromServices] INotificationStorageService notificationStorage,
            [FromServices] INotificationService notificationService,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorChatNotFound"],
                TargetArea = "Admins",
                TargetPage = "TechnicalSupport/Clients"
            };

            if (!ObjectId.TryParse(id, out ObjectId supportTicketObjectId))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            Expression<Func<ClientSupportTicket, bool>> filter = c => c.Id == supportTicketObjectId;

            var projection = Builders<ClientSupportTicket>.Projection.Exclude(ct => ct.Messages);

            ClientSupportTicket supportTicket = await supportRepository.GetOneAsync(filter, projection);

            if (supportTicket == null)
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            var update = Builders<ClientSupportTicket>.Update.Set(cs => cs.Status, SupportTicketStatus.Processed);

            DatabaseOperationResult operationResult = await supportRepository.UpdateOneAsync(filter, update);

            if (operationResult.Result)
            {
                FilterDefinition<Client> clientFilter = Builders<Client>.Filter.Eq(c => c.Id, supportTicket.ClientId);

                ProjectionDefinition<Client, AccountNotificationInfo> clientProjection = Builders<Client>.Projection.As<AccountNotificationInfo>();

                AccountNotificationInfo clientInfo = await clientsRepository.GetOneAsAsync(clientFilter, clientProjection);

                if (clientInfo?.EnableNotifications == true)
                {
                    Dictionary<string, string> dataPayload = new Dictionary<string, string>
                    {
                        { Notifications.Event, Notifications.ClientSupportTicketWasClosed },
                        { Notifications.Uid, clientInfo.Uid.ToString() }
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

                    BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToClient(clientInfo.Id, appNotification));

                    if (!string.IsNullOrWhiteSpace(clientInfo?.Token))
                    {
                        NotificationPayload notificationPayload;

                        if (clientInfo.Language == Application.EnglishLanguage)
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

                        BackgroundJob.Enqueue(() => notificationService.NotifyClientAsync(notificationPayload, dataPayload, clientInfo.Token, null));
                    }
                }

                return RedirectToPage("/TechnicalSupport/Clients", new { area = "Admins" });
            }
            else
            {
                messageModel.Message = localizer["errorGeneral"];

                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
