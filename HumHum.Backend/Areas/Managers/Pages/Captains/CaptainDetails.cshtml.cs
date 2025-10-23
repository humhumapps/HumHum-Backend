using Hangfire;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Managers;
using HumHum.Backend.ViewModels.Managers.Captains;
using HumHum.Backend.ViewModels.Shared.Captains;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Managers.Pages.Captains
{
    public class CaptainDetailsModel : PageModel
    {
        private readonly IDatabaseRepository<Company> companiesRepository;
        private readonly IDatabaseRepository<CaptainDocumentCategory> documentsCategoriesRepository;
        private readonly IDatabaseRepository<City> citiesRepository;
        private readonly IComplexQueriesRepository complexRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        public GeoConfiguration GeoConfiguration { get; set; }

        [FromQuery(Name = "id")]
        public string Id { get; set; } = "";

        [BindProperty]
        public CaptainViewModel ViewModel { get; set; }

        [BindProperty]
        public EditCompanyCaptainViewModel EditCaptainViewModel { get; set; }

        public List<City> Cities { get; set; }

        public List<CompanyViewModel> Companies { get; set; }

        public List<CaptainDocumentCategory> DocumentsCategories { get; set; }

        public CompanyManager LoggedInManager { get; set; }

        public CompanyManager Manager { get; set; }

        public CaptainDetailsModel(IDatabaseRepository<Company> companiesRepository,
            IDatabaseRepository<CaptainDocumentCategory> documentsCategoriesRepository,
            IDatabaseRepository<City> citiesRepository,
            IComplexQueriesRepository complexRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext,
            IOptions<GeoConfiguration> geoConfiguration)
        {
            this.companiesRepository = companiesRepository;
            this.documentsCategoriesRepository = documentsCategoriesRepository;
            this.citiesRepository = citiesRepository;
            this.companiesRepository = companiesRepository;
            this.complexRepository = complexRepository;
            this.localizer = localizer;

            GeoConfiguration = geoConfiguration.Value;

            var claims = httpContext.HttpContext.User;

            LoggedInManager = new CompanyManager()
            {
                Id = new ObjectId(claims.FindFirst(Const.Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                ManagerEmail = claims.FindFirst(ClaimTypes.Email).Value
            };
        }

        public async Task<IActionResult> OnGet()
        {
            FilterDefinition<Company> companyFilter = Builders<Company>.Filter.Eq(a => a.Id, LoggedInManager.Id);

            ProjectionDefinition<Company, CompanyManager> projection = Builders<Company>.Projection.As<CompanyManager>();

            Manager = await companiesRepository.GetOneAsAsync(companyFilter, projection);

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Captains/Index", new { area = "Managers" });
            }

            ObjectId captainId = new ObjectId(Id);

            FilterDefinition<Captain> filter = Builders<Captain>.Filter.Where(c => c.Id == captainId && c.CompanyId == LoggedInManager.Id);

            ViewModel = await complexRepository.GetCaptainAsync(filter);

            if (ViewModel == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorCaptainNotFound"],
                    TargetArea = "Managers",
                    TargetPage = "Captains/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            DocumentsCategories = await documentsCategoriesRepository.GetAllAsync();

            ViewModel.Documents.ForEach(d => d.DocumentCategory = DocumentsCategories.FirstOrDefault(category => category.Id == d.CategoryId));

            Cities = await citiesRepository.GetAllAsync();

            FilterDefinition<Company> captainsCompaniesFilter = Builders<Company>.Filter.Eq(c => c.AccountType, CompanyAccountType.CaptainsCompany);

            ProjectionDefinition<Company, CompanyViewModel> companyProjection = Builders<Company>.Projection.As<CompanyViewModel>();

            Companies = await companiesRepository.GetManyAsAsync(captainsCompaniesFilter, companyProjection);

            DocumentsCategories = await documentsCategoriesRepository.GetAllAsync();

            FilterDefinition<Employee> employeesFilter = Builders<Employee>.Filter.Empty;

            ProjectionDefinition<Employee, EmployeeViewModel> employeesProjection = Builders<Employee>.Projection.As<EmployeeViewModel>();

            return Page();
        }

        public async Task<JsonResult> OnPost([FromServices] IServiceProvider serviceProvider,
            [FromServices] IFilesService filesService,
            [FromServices] IStorageService storageService,
            [FromServices] IDatabaseRepository<Captain> captainsRepository)
        {
            var validationContext = new ValidationContext(EditCaptainViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId captainId = new ObjectId(EditCaptainViewModel.Id);

            Expression<Func<Captain, bool>> filter = c => c.Id == captainId;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            if (captain == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCaptainNotFound" , localizer["errorCaptainNotFound"].Value }
                };

                return new JsonResult(response);
            }

            List<CaptainDocumentCategory> categories = await documentsCategoriesRepository.GetAllAsync();

            List<CaptainDocument> captainDocuments = captain.Documents
                .Where(d => !EditCaptainViewModel.DeletedImageUrls.Any(url => d.DocumentFileUrl == url)).ToList();

            bool isComplete = categories.All(category =>
            {
                return captainDocuments.Any(d => d.CategoryId == category.Id) ||
                 (EditCaptainViewModel.CaptainDocumentsImages?.Any(file => file.Name == category.Id.ToString()) ?? false);
            });

            if (!isComplete)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "captain-documents" , localizer["errorCaptainDocuments"].Value }
                };

                return new JsonResult(response);
            }

            ObjectId cityId = new ObjectId(EditCaptainViewModel.CityId);

            FilterDefinition<City> cityFilter = Builders<City>.Filter.Eq(c => c.Id, cityId);

            City city = await citiesRepository.GetOneAsync(cityFilter);

            if (city == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { nameof(EditCaptainViewModel.CityId)  , localizer["errorCityNotFound"].Value }
                };

                return new JsonResult(response);
            }

            DateTime.SpecifyKind(EditCaptainViewModel.Birthdate.Value, DateTimeKind.Utc);

            string vehicleNumber = $"{EditCaptainViewModel.LicensePlateNumbers} {EditCaptainViewModel.LicensePlateLetters}";

            string citcVehicleNumber = Captain.GetCITCVehicleNumber(EditCaptainViewModel.LicensePlateNumbers, EditCaptainViewModel.LicensePlateLetters);

            var update = Builders<Captain>.Update
                .Set(c => c.CityId, cityId)
                .Set(c => c.AccountStatus, EditCaptainViewModel.AccountStatus)
                .Set(c => c.Name, EditCaptainViewModel.Name)
                .Set(c => c.Gender, EditCaptainViewModel.Gender)
                .Set(c => c.MobileNumber, EditCaptainViewModel.MobileNumber)
                .Set(c => c.Email, EditCaptainViewModel.Email)
                .Set(c => c.Birthdate, EditCaptainViewModel.Birthdate)
                .Set(c => c.IdNumber, EditCaptainViewModel.IdNumber)
                .Set(c => c.LicenseType, EditCaptainViewModel.LicenseType)
                .Set(c => c.SequenceNumber, EditCaptainViewModel.SequenceNumber)
                .Set(c => c.VehicleType, EditCaptainViewModel.VehicleType)
                .Set(c => c.VehicleNumber, vehicleNumber)
                .Set(c => c.LicensePlateLetters, EditCaptainViewModel.LicensePlateLetters)
                .Set(c => c.LicensePlateNumbers, EditCaptainViewModel.LicensePlateNumbers)
                .Set(c => c.VehicleLicenseType, EditCaptainViewModel.VehicleLicenseType)
                .Set(c => c.HasSalary, EditCaptainViewModel.HasSalary)
                .Set(c => c.Salary, EditCaptainViewModel.Salary)
                .Set(c => c.CITCCarNumber, citcVehicleNumber);

            if (EditCaptainViewModel.AccountStatus == AccountStatus.Blocked)
            {
                update = update
                    .Set(c => c.Availability, false)
                    .Set(c => c.Uid, null);
            }

            if (!string.IsNullOrWhiteSpace(EditCaptainViewModel.Password))
            {
                var passwordHasher = new PasswordHasher<Captain>();

                string hashedPassword = await Task.Run(() => passwordHasher.HashPassword(captain, EditCaptainViewModel.Password));

                update = update.Set(c => c.Password, hashedPassword);
            }

            if (EditCaptainViewModel.ProfilePhoto != null)
            {
                string fileName = filesService.CreateFileName(captainId.ToString(), EditCaptainViewModel.ProfilePhoto);

                (bool result, string url) imageUploadResult = await storageService.StoreFileAsync(storageService
                    .GetConfiguration().CaptainsContainer, fileName, EditCaptainViewModel.ProfilePhoto, true);

                if (!imageUploadResult.result)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(EditCaptainViewModel.ProfilePhoto) , localizer["errorUploadProfilePhoto"].Value }
                };

                    return new JsonResult(response);
                }

                update = update.Set(c => c.ProfilePhoto, imageUploadResult.url);
            }

            if (EditCaptainViewModel.CaptainDocumentsImages != null)
            {
                foreach (CaptainDocumentCategory category in categories)
                {
                    IFormFile file = EditCaptainViewModel.CaptainDocumentsImages[category.Id.ToString()];

                    if (file == null)
                    {
                        continue;
                    }

                    string id = string.Format(CultureInfo.InvariantCulture, "{0}_{1}", category.Id.ToString(), captainId);
                    string documentFileName = filesService.CreateFileName(id, file: file);

                    (bool result, string url) documentUploadResult = await storageService.StoreFileAsync(storageService
                        .GetConfiguration().CaptainsDocumentsContainer, documentFileName, file, true);

                    if (!documentUploadResult.result)
                    {
                        response.Result = false;
                        response.Errors = new Dictionary<string, string> {
                        { "captain-documents" , localizer["errorUploadCaptainDocuments"].Value }
                    };

                        return new JsonResult(response);
                    }

                    CaptainDocument driverDocument = new CaptainDocument()
                    {
                        Id = ObjectId.GenerateNewId(),
                        CategoryId = category.Id,
                        DocumentFileName = documentFileName,
                        DocumentFileUrl = documentUploadResult.url
                    };

                    captainDocuments.Add(item: driverDocument);
                }
            }

            update = update.Set(c => c.Documents, captainDocuments.Distinct(new CaptainDocumentComparer()));

            DatabaseOperationResult operationResult = await captainsRepository.FindAndUpdateOneAsync(filter, update);

            if (!operationResult.Result)
            {
                MongoWriteException ex = operationResult.Error as MongoWriteException;

                string innerException = ex?.InnerException?.ToString() ?? "";
                KeyValuePair<string, string> errorMessage;

                if (innerException.IndexOf(Captain.MobileNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditCaptainViewModel.MobileNumber), localizer["errorDuplicateCaptainMobileNumber"].Value);
                }
                else if (innerException.IndexOf(Captain.EmailUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditCaptainViewModel.Email), localizer["errorDuplicateCaptainEmail"].Value);
                }
                else if (innerException.IndexOf(Captain.IdNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditCaptainViewModel.IdNumber), localizer["errorDuplicateCaptainIdNumber"].Value);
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

            captain = operationResult.Data as Captain;

            response.Result = true;

            if (captain.AccountStatus == EditCaptainViewModel.AccountStatus)
            {
                return new JsonResult(response);
            }

            if (captain == null || (!captain.EnableNotifications && string.IsNullOrWhiteSpace(captain.Token)))
            {
                return new JsonResult(response);
            }

            string accountStatusMessage;

            switch (captain.AccountStatus)
            {
                case AccountStatus.Active:
                    accountStatusMessage = "captainAccountActiveMessage";
                    break;
                case AccountStatus.Pending:
                    accountStatusMessage = "captainAccountPendingMessage";
                    break;
                case AccountStatus.Blocked:
                    accountStatusMessage = "captainAccountBlockedMessage";
                    break;
                default:
                    return new JsonResult(response);
            }

            Dictionary<string, string> dataPayload = new Dictionary<string, string>
            {
                { Notifications.Event, Notifications.CaptainAccountStatusChanged },
                { Notifications.Uid, captain.Uid.ToString() }
            };

            IStringLocalizer<BackgroundServicesResources> backgroundServicesLocalizer = serviceProvider.GetService<IStringLocalizer<BackgroundServicesResources>>();

            AppNotification appNotification = new AppNotification()
            {
                ArabicTitle = localizer["appName"],
                EnglishTitle = localizer["appName"],
                ArabicMessage = backgroundServicesLocalizer[$"{accountStatusMessage}Ar"],
                EnglishMessage = backgroundServicesLocalizer[$"{accountStatusMessage}En"],
                Link = null,
                Data = dataPayload,
                IsRead = false,
                Time = DateTime.UtcNow
            };

            var notificationStorage = serviceProvider.GetService<INotificationStorageService>();

            BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(captain.Id, appNotification));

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

            INotificationService notificationService = serviceProvider.GetService<INotificationService>();

            BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(notificationPayload, dataPayload, captain.Token, null, null));

            return new JsonResult(response);
        }
    }
}
