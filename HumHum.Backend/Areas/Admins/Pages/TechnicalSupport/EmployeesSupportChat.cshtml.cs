using Hangfire;
using HumHum.Backend.Areas.Partners;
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
    public class EmployeesSupportChatModel : PageModel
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

        public EmployeesSupportChatModel(IDatabaseRepository<Admin> adminsRepository,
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

            bool? isAuthorized = Admin?.IsAuthorized(Admin.EmployeesTechnicalSupportPermission);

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
                return RedirectToPage("/TechnicalSupport/Employees", new { area = "Admins" });
            }

            Admins = await adminsRepository.GetAllAsync();

            ObjectId employeeId = new ObjectId(Id);

            ViewModel = await repository.GetEmployeeSupportChat(employeeId);

            if (ViewModel == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorChatNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "TechnicalSupport/Employees"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            return Page();
        }

        public async Task<IActionResult> OnPostSendChatImage([FromForm] string Id,
            [FromForm] IFormFile MessageImage,
            [FromServices] IDatabaseRepository<EmployeeSupportChat> supportRepository,
            [FromServices] IServiceProvider serviceProvider,
            [FromServices] ILogger<EmployeesSupportChatModel> logger)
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

            Expression<Func<EmployeeSupportChat, bool>> filter = c => c.Id == supportTicketObjectId;

            var projection = Builders<EmployeeSupportChat>.Projection.Exclude(ct => ct.Messages);

            EmployeeSupportChat supportChat = await supportRepository.GetOneAsync(filter, projection);

            if (supportChat == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string>()
                {
                    { "errorChatNotFound", localizer["errorChatNotFound"] }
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

            EmployeeSupportChatMessage chatMessage = new EmployeeSupportChatMessage()
            {
                Id = messageId,
                UserId = LoggedInAdmin.Id,
                AccountType = SupportChatAccountType.Admin,
                Message = uploadResult.url,
                MessageType = MessageType.Image,
                SendTime = DateTime.UtcNow
            };

            UpdateDefinition<EmployeeSupportChat> supportChatUpdate = Builders<EmployeeSupportChat>.Update
                .Push(cs => cs.Messages, chatMessage)
                .Set(cs => cs.UpdatedAt, DateTime.UtcNow);

            filter = c => c.Id == supportTicketObjectId;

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

            await ChatHubUtils.TryNotifyUser<PartnersEmployeesSupportChatHub, EmployeeSupportChatMessage>(supportChat.EmployeeId.ToString(), chatMessage, serviceProvider, logger);

            Expression<Func<Employee, bool>> employeeFilter = c => c.Id == supportChat.EmployeeId;

            ProjectionDefinition<Employee> employeeProjection = Builders<Employee>.Projection
                .Include(c => c.Token)
                .Include(c => c.Language)
                .Include(c => c.EnableNotifications);

            var employeesRepository = serviceProvider.GetService<IDatabaseRepository<Employee>>();

            Employee employee = await employeesRepository.GetOneAsync(employeeFilter, employeeProjection);

            if (employee?.EnableNotifications == true)
            {
                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.EmployeeNewSupportChatMessageEvent },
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

                if (!string.IsNullOrWhiteSpace(employee?.Token))
                {
                    NotificationPayload notificationPayload;

                    if (employee.Language == Application.EnglishLanguage)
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

                    BackgroundJob.Enqueue(() => notificationService.NotifyEmployeeAsync(notificationPayload, dataPayload, employee.Token, null));
                }
            }

            response.Result = true;

            return new JsonResult(response);
        }
    }
}
