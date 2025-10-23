using Hangfire;
using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.Areas.Admins;
using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Captains.Controllers
{
    [Area("Captains")]
    [Authorize(AuthenticationSchemes = Global.CaptainsScheme, Policy = Global.CaptainPolicy, Roles = Global.CaptainRole)]
    public class TechnicalSupportController : Controller
    {
        [HttpGet]
        public async Task<JsonResult> GetCategories([FromServices] IDatabaseRepository<CaptainSupportTicketCategory> repository, [FromServices] IStringLocalizer<SharedResource> localizer)
        {
            FilterDefinition<CaptainSupportTicketCategory> filter = Builders<CaptainSupportTicketCategory>
                .Filter.Where(s => s.Subcategories.Count > 0);

            SortDefinition<CaptainSupportTicketCategory> sort = Builders<CaptainSupportTicketCategory>
                .Sort.Ascending(s => s.Position);

            List<CaptainSupportTicketCategory> categories = await repository.GetManyAsync(filter, sort: sort);

            ApiResponse apiResponse;

            if (categories.Count > 0)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    ArrayData = categories
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.SupportTicketCategoryNotFound,
                    Messages = new() { localizer["errorTechnicalSupportNotAvailable"] }
                };
            }

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> AddSupportTicket([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromForm][DatabaseObjectId(true, ErrorMessage = "errorInvalidSupportTicketCategory")] string supportTicketCategoryId,
            [FromForm][DatabaseObjectId(true, ErrorMessage = "errorInvalidSupportTicketSubcategory")] string supportTicketSubcategoryId,
            [FromServices] IDatabaseRepository<Captain> captainsRepository,
            [FromServices] IAccountService accountService,
            [FromServices] IDatabaseRepository<CaptainSupportTicket> captainSupportTicketsRepository,
            [FromServices] IDatabaseRepository<CaptainSupportTicketCategory> categoriesRepository,
            [FromServices] IStringLocalizer<SharedResource> localizer,
            [FromServices] IEncryptionService encryptionService,
            [FromServices] TelegramApiService telegramApiService,
            [FromServices] IServiceProvider serviceProvider
            )
        {
            ApiResponse apiResponse;

            if (!ModelState.IsValid || !ObjectId.TryParse(supportTicketCategoryId, out ObjectId categoryId))
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.SupportTicketCategoryNotFound,
                    Messages = new List<string>() { localizer["errorSupportTicketTitleRequired"] }
                };

                return new JsonResult(apiResponse);
            }

            if (!ObjectId.TryParse(supportTicketSubcategoryId, out ObjectId subcategoryId))
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.SupportTicketSubcategoryNotFound,
                    Messages = new List<string>() { localizer["errorSupportTicketSubtitleRequired"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            FilterDefinition<CaptainSupportTicketCategory> categoryFilter = Builders<CaptainSupportTicketCategory>.Filter.Eq(cs => cs.Id, categoryId);

            CaptainSupportTicketCategory category = await categoriesRepository.GetOneAsync(categoryFilter);

            if (category == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.SupportTicketCategoryNotFound,
                    Messages = new() { localizer["errorInvalidSupportTicketCategory"] }
                };

                return new JsonResult(apiResponse);
            }

            CaptainSupportTicketSubcategory subcategory = category.Subcategories.FirstOrDefault(sc => sc.Id == subcategoryId);

            if (subcategory == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.SupportTicketSubcategoryNotFound,
                    Messages = new() { localizer["errorInvalidSupportTicketSubcategory"] }
                };

                return new JsonResult(apiResponse);
            }

            FilterDefinition<CaptainSupportTicket> supportTicketsFilter = Builders<CaptainSupportTicket>.Filter
                .Where(cs => cs.CaptainId == captain.Id && cs.Status == SupportTicketStatus.Processing);

            bool anyOpenTickets = await captainSupportTicketsRepository.CountAsync(supportTicketsFilter) > 0;

            if (anyOpenTickets)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OpenSupportTicket,
                    Messages = new List<string>() { localizer["errorOpenSupportTicket"] }
                };

                return new JsonResult(apiResponse);
            }

            DateTime now = DateTime.UtcNow;

            string title = string.Format(localizer["captainTechnicalSupportWelcomeTitle"], captain.Name);

            string subtitle = localizer["captainTechnicalSupportWelcomeSubtitle"];

            string message = $"{title}{Environment.NewLine}{subtitle}";

            CaptainSupportChatMessage welcomeMessage = new CaptainSupportChatMessage()
            {
                Id = ObjectId.GenerateNewId(),
                UserId = ObjectId.Empty,
                AccountType = SupportChatAccountType.Admin,
                Message = message,
                MessageType = MessageType.Text,
                SendTime = now
            };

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
                Messages = new List<CaptainSupportChatMessage>()
                {
                    welcomeMessage
                },
                CreatedAt = now,
                UpdatedAt = now
            };

            DatabaseOperationResult operationResult = await captainSupportTicketsRepository.InsertOneAsync(supportTicket);

            if (operationResult.Result)
            {
                await tryNotifyAdmins(serviceProvider, "NewCaptainSupportTicket", supportTicket.Id);

                BackgroundJob.Enqueue(() => telegramApiService.NotifyNewCaptainSupportTicket(supportTicket.Id, supportTicket.SerialNumber, captain));

                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = supportTicket
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new List<string>() { localizer["errorGeneral"] }
                };
            }

            return new JsonResult(apiResponse);
        }

        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetSupportTickets([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromServices] IDatabaseRepository<Captain> captainsRepository,
            [FromServices] IAccountService accountService,
            [FromServices] IDatabaseRepository<CaptainSupportTicket> captainSupportTicketsRepository,
            [FromServices] IStringLocalizer<SharedResource> localizer, int page = 1)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            var supportTicketsFilter = new ExpressionFilterDefinition<CaptainSupportTicket>(c => c.CaptainId == captain.Id);

            var supportTicketsProjection = Builders<CaptainSupportTicket>.Projection.As<SupportTicketSummary>();

            (long count, IReadOnlyList<SupportTicketSummary> documents) results = await captainSupportTicketsRepository
                .GetManyAsync(page, Application.DefaultApiPageSize, supportTicketsFilter, supportTicketsProjection);

            int pages = (int)(((results.count - 1) / Application.DefaultApiPageSize) + 1);

            int currentPage = page > pages ? pages : page;

            PaginationModel<SupportTicketSummary> model = new PaginationModel<SupportTicketSummary>(currentPage,
                Application.DefaultApiPageSize, results.count, results.documents);

            apiResponse = new ApiResponse()
            {
                Code = ApiCodes.Success,
                Data = model
            };

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        public async Task<JsonResult> SendSupportChatImageMessage([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromForm] string supportTicketId,
            [FromForm][Required(ErrorMessage = "errorImageRequired")] IFormFile image,
            [FromServices] IDatabaseRepository<Captain> captainsRepository,
            [FromServices] IAccountService accountService,
            [FromServices] IDatabaseRepository<CaptainSupportTicket> supportTicketRepository,
            [FromServices] IStringLocalizer<SharedResource> localizer,
            [FromServices] IServiceProvider serviceProvider)
        {
            ApiResponse apiResponse;

            if (!ModelState.IsValid || image == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new List<string>() { localizer["errorInvalidInput"] }
                };

                return new JsonResult(apiResponse);
            }

            if (!ObjectId.TryParse(supportTicketId, out ObjectId supportTicketObjectId))
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.IncorrectParameters,
                    Messages = new List<string>() { localizer["errorInvalidInput"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            Expression<Func<CaptainSupportTicket, bool>> supportChatFilter = cs => cs.Id == supportTicketObjectId && cs.CaptainId == captain.Id;

            CaptainSupportTicket supportTicket = await supportTicketRepository.GetOneAsync(supportChatFilter);

            if (supportTicket == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.SupportTicketNotFound,
                    Messages = new() { localizer["errorSupportTicketNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (supportTicket.Status == SupportTicketStatus.Processed)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.AlreadyClosedSupportTicket,
                    Messages = new() { localizer["errorClosedTicket"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId messageId = ObjectId.GenerateNewId();

            IFilesService filesService = serviceProvider.GetService<IFilesService>();

            string fileName = filesService.CreateFileName(messageId.ToString(), image);

            IStorageService storageService = serviceProvider.GetService<IStorageService>();

            (bool result, string url) uploadResult = await storageService
                .StoreFileAsync(storageService.GetConfiguration().SupportChatContainer, fileName, image);

            if (!uploadResult.result)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UploadError,
                    Messages = new() { localizer["errorUploadImage"] }
                };

                return new JsonResult(apiResponse);
            }

            CaptainSupportChatMessage chatMessage = new CaptainSupportChatMessage()
            {
                Id = messageId,
                UserId = captain.Id,
                AccountType = SupportChatAccountType.Captain,
                Message = uploadResult.url,
                MessageType = MessageType.Image,
                SendTime = DateTime.UtcNow
            };

            UpdateDefinition<CaptainSupportTicket> supportChatUpdate = Builders<CaptainSupportTicket>.Update
                .Push(cs => cs.Messages, chatMessage)
                .Set(cs => cs.Status, SupportTicketStatus.Processing)
                .Set(cs => cs.UpdatedAt, DateTime.UtcNow);

            var ordersChatsRepository = serviceProvider.GetService<IDatabaseRepository<CaptainSupportTicket>>();

            DatabaseOperationResult operationResult = await ordersChatsRepository.UpdateOneAsync(supportChatFilter, supportChatUpdate);

            if (operationResult.Result != true || operationResult.IsModified != true)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Data = localizer["errorGeneral"]
                };

                return new JsonResult(apiResponse);
            }

            await tryNotifyAdmins(serviceProvider, "NewCaptainMessage", supportTicketObjectId.ToString());

            //await tryNotifyEmployees(serviceProvider, chatMessage);

            Expression<Func<Admin, bool>> adminsFilter = a => a.Token != null;

            ProjectionDefinition<Admin> adminsProjection = Builders<Admin>.Projection
                .Include(a => a.Token)
                .Include(a => a.Language);

            var adminsRepository = serviceProvider.GetService<IDatabaseRepository<Admin>>();

            List<Admin> admins = await adminsRepository.GetManyAsync(adminsFilter, adminsProjection);

            /*            Expression<Func<Employee, bool>> employeesFilter = e => e.Token != null;

                        ProjectionDefinition<Employee, string> employeesProjection = Builders<Employee>.Projection
                            .Expression(e => e.Token);

                        var employeesRepository = serviceProvider.GetService<IDatabaseRepository<Employee>>();

                        List<string> employeesTokens = await employeesRepository.GetManyAsAsync(employeesFilter, employeesProjection);

                        List<string> allTokens = adminsTokens.Concat(employeesTokens).ToList();*/

            if (admins.Count > 0)
            {
                var backgroundServiceLocalizer = serviceProvider.GetService<IStringLocalizer<BackgroundServicesResources>>();

                NotificationPayload arabicNotificationPayload = new NotificationPayload()
                {
                    Title = backgroundServiceLocalizer["appName"],
                    Body = string.Format(backgroundServiceLocalizer["newCaptainSupportMessageAr"], captain.Name),
                    Sound = Notifications.SoundFileName
                };

                NotificationPayload englishNotificationPayload = new NotificationPayload()
                {
                    Title = backgroundServiceLocalizer["appName"],
                    Body = string.Format(backgroundServiceLocalizer["newCaptainSupportMessageEn"], captain.Name),
                    Sound = Notifications.SoundFileName
                };

                Dictionary<string, string> dataPayload = new Dictionary<string, string>
                {
                    { Notifications.Event, Notifications.CaptainNewSupportChatMessageEvent },
                    { Notifications.Data,  await JsonConvertUtils.SerializeAsync(chatMessage) }
                };

                var notificationService = serviceProvider.GetService<INotificationService>();

                List<string> adminsArabicTokens = new List<string>();
                List<string> adminsEnglishTokens = new List<string>();

                foreach (Admin a in admins)
                {
                    if (string.IsNullOrWhiteSpace(a.Token))
                    {
                        continue;
                    }

                    if (a.Language == Application.EnglishLanguage)
                    {
                        adminsEnglishTokens.Add(a.Token);
                    }
                    else
                    {
                        adminsArabicTokens.Add(a.Token);
                    }
                }

                BackgroundJob.Enqueue(() => notificationService.NotifyAdminsAsync(arabicNotificationPayload, dataPayload, adminsArabicTokens, null));

                BackgroundJob.Enqueue(() => notificationService.NotifyAdminsAsync(englishNotificationPayload, dataPayload, adminsEnglishTokens, null));
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = chatMessage
            };

            return new JsonResult(apiResponse);
        }

        private async Task<bool> tryNotifyAdmins(IServiceProvider serviceProvider, string eventName, object data)
        {
            try
            {
                var adminsHub = serviceProvider.GetService<IHubContext<AdminsSupportChatHub>>();

                await adminsHub.Clients.All.SendAsync(eventName, data);

                return true;
            }
            catch (Exception ex)
            {
                var logger = serviceProvider.GetService<ILogger<TechnicalSupportController>>();

                logger.LogWarning(LoggingEvents.NotifyAdminsCaptainChatMessage, ex, "Failed to notify admins");
            }

            return false;
        }

        /*        private async Task<bool> tryNotifyEmployees(IServiceProvider serviceProvider, CaptainSupportChatMessage message)
                {
                    try
                    {
                        var employeesHub = serviceProvider.GetService<IHubContext<EmployeesSupportChatHub>>();

                        await employeesHub.Clients.All.SendAsync("NewMessage", message);

                        return true;
                    }
                    catch (Exception ex)
                    {
                        var logger = serviceProvider.GetService<ILogger<GeneralController>>();

                        logger.LogWarning(LoggingEvents.NotifyEmployeesCaptainChatMessage, ex, "Failed to notify employees");
                    }

                    return false;
                }*/
    }
}
