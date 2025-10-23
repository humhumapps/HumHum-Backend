using Hangfire;
using HumHum.Backend.ApiModels.CITC;
using HumHum.Backend.ApiModels.TransportGeneralAuthority;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.Services;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Shared.Captains;
using HumHum.Backend.ViewModels.Website;
using HumHum.Backend.ViewModels.Website.Captains;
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
using System.Security.Claims;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Admins.Pages.Captains
{
    public class CaptainDetailsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<CaptainDocumentCategory> documentsCategoriesRepository;
        private readonly IDatabaseRepository<City> citiesRepository;
        private readonly IDatabaseRepository<Company> companiesRepository;
        private readonly IDatabaseRepository<Employee> employeesRepository;
        private readonly IDatabaseRepository<VehicleBrand> vehiclesBrandsRepository;
        private readonly IComplexQueriesRepository complexRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        public GeoConfiguration GeoConfiguration { get; set; }

        [FromQuery(Name = "id")]
        public string Id { get; set; } = "";

        [BindProperty]
        public CaptainViewModel ViewModel { get; set; }

        [BindProperty]
        public EditCaptainViewModel EditCaptainViewModel { get; set; }

        public List<City> Cities { get; set; }

        public List<CompanyViewModel> Companies { get; set; }

        public List<CaptainDocumentCategory> DocumentsCategories { get; set; }

        public List<EmployeeViewModel> Employees { get; set; }

        public List<VehicleBrand> VehiclesBrands { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public CaptainDetailsModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<CaptainDocumentCategory> documentsCategoriesRepository,
            IDatabaseRepository<City> citiesRepository,
            IDatabaseRepository<Company> companiesRepository,
            IDatabaseRepository<Employee> employeesRepository,
            IDatabaseRepository<VehicleBrand> vehiclesBrandsRepository,
            IComplexQueriesRepository complexRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext,
            IOptions<GeoConfiguration> geoConfiguration)
        {
            this.adminsRepository = adminsRepository;
            this.documentsCategoriesRepository = documentsCategoriesRepository;
            this.citiesRepository = citiesRepository;
            this.companiesRepository = companiesRepository;
            this.employeesRepository = employeesRepository;
            this.vehiclesBrandsRepository = vehiclesBrandsRepository;
            this.complexRepository = complexRepository;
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

            bool? isAuthorized = Admin?.IsAuthorized(Admin.CaptainsPermission);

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
                return RedirectToPage("/Captains/Index", new { area = "Admins" });
            }

            ObjectId captainId = new ObjectId(Id);

            FilterDefinition<Captain> filter = Builders<Captain>.Filter.Eq(c => c.Id, captainId);

            ViewModel = await complexRepository.GetCaptainAsync(filter);

            if (ViewModel == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorCaptainNotFound"],
                    TargetArea = "Admins",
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

            Employees = await employeesRepository.GetManyAsAsync(employeesFilter, employeesProjection);

            VehiclesBrands = await vehiclesBrandsRepository.GetAllAsync();

            return Page();
        }

        public async Task<JsonResult> OnPost([FromServices] IServiceProvider serviceProvider,
            [FromServices] IFilesService filesService,
            [FromServices] IStorageService storageService,
            [FromServices] IDatabaseRepository<Captain> captainsRepository,
            [FromServices] TransportGeneralAuthorityService tgaService,
            [FromServices] CITCService citcService)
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

            FilterDefinition<Captain> filter = Builders<Captain>.Filter.Eq(c => c.Id, captainId);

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

            ObjectId? companyId = string.IsNullOrWhiteSpace(EditCaptainViewModel.CompanyId) ? null :
                new ObjectId(EditCaptainViewModel.CompanyId);

            if (companyId != null)
            {
                FilterDefinition<Company> companyFilter = Builders<Company>.Filter.Eq(e => e.Id, companyId.Value);

                Company company = await companiesRepository.GetOneAsync(companyFilter);

                if (company == null)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(EditCaptainViewModel.CompanyId)  , localizer["errorCompanyNotFound"].Value }
                };

                    return new JsonResult(response);
                }

                if (company.AccountType != CompanyAccountType.CaptainsCompany)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(EditCaptainViewModel.CompanyId)  , localizer["errorSelectCaptainsCompany"].Value }
                };

                    return new JsonResult(response);
                }
            }

            ObjectId? employeeId = string.IsNullOrWhiteSpace(EditCaptainViewModel.EmployeeId) ? null :
                new ObjectId(EditCaptainViewModel.EmployeeId);

            if (employeeId != null)
            {
                FilterDefinition<Employee> employeeFilter = Builders<Employee>.Filter.Eq(e => e.Id, employeeId.Value);

                Employee employee = await employeesRepository.GetOneAsync(employeeFilter);

                if (employee == null)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(EditCaptainViewModel.EmployeeId)  , localizer["errorEmployeeNotFound"].Value }
                };

                    return new JsonResult(response);
                }
            }

            ObjectId? vehicleBrandId = string.IsNullOrWhiteSpace(EditCaptainViewModel.VehicleBrandId) ? null : new ObjectId(EditCaptainViewModel.VehicleBrandId);

            ObjectId? vehicleModelId = string.IsNullOrWhiteSpace(EditCaptainViewModel.VehicleModelId) ? null : new ObjectId(EditCaptainViewModel.VehicleModelId);

            VehicleBrandData vehicleBrandData = new VehicleBrandData()
            {
                BrandId = vehicleBrandId,
                ModelId = vehicleModelId
            };

            if (vehicleBrandId != null)
            {
                FilterDefinition<VehicleBrand> vehicleBrandFilter = Builders<VehicleBrand>.Filter.Eq(vb => vb.Id, vehicleBrandId.Value);

                VehicleBrand vehicleBrand = await vehiclesBrandsRepository.GetOneAsync(vehicleBrandFilter);

                if (vehicleBrand == null)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(RegisterViewModel.VehicleBrandId), localizer["errorVehicleBrandNotFound"].Value }
                };

                    return new JsonResult(response);
                }

                vehicleBrandData.BrandName = vehicleBrand.Name;

                if (vehicleModelId != null)
                {
                    VehicleModel vehicleModel = vehicleBrand.Models.FirstOrDefault(vm => vm.Id == vehicleModelId);

                    if (vehicleModel == null)
                    {
                        response.Result = false;
                        response.Errors = new Dictionary<string, string> {
                            { nameof(RegisterViewModel.VehicleModelId), localizer["errorVehicleModelNotFound"].Value }
                        };

                        return new JsonResult(response);
                    }

                    vehicleBrandData.ModelName = vehicleModel.Name;
                }
                else
                {
                    vehicleBrandData.ModelName = EditCaptainViewModel.OtherVehicleModelName;
                }
            }
            else
            {
                vehicleBrandData.BrandName = EditCaptainViewModel.OtherVehicleBrandName;
                vehicleBrandData.ModelName = EditCaptainViewModel.OtherVehicleModelName;
            }

            DateTime.SpecifyKind(EditCaptainViewModel.Birthdate.Value, DateTimeKind.Utc);

            string vehicleNumber = $"{EditCaptainViewModel.LicensePlateNumbers} {EditCaptainViewModel.LicensePlateLetters}";

            string citcVehicleNumber = Captain.GetCITCVehicleNumber(EditCaptainViewModel.LicensePlateNumbers, EditCaptainViewModel.LicensePlateLetters);

            var update = Builders<Captain>.Update
                .Set(c => c.CityId, cityId)
                .Set(c => c.CompanyId, companyId)
                .Set(c => c.EmployeeId, employeeId)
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
                .Set(c => c.VehicleBrandData, vehicleBrandData)
                .Set(c => c.HasSalary, EditCaptainViewModel.HasSalary)
                .Set(c => c.Salary, EditCaptainViewModel.Salary)
                .Set(c => c.CITCRegionId, EditCaptainViewModel.CITCRegionId)
                .Set(c => c.CITCCityId, EditCaptainViewModel.CITCCityId)
                .Set(c => c.CITCIdentityTypeId, EditCaptainViewModel.CITCIdentityTypeId)
                .Set(c => c.CITCCarTypeId, EditCaptainViewModel.CITCCarTypeId)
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

            /*            ProjectionDefinition<Captain> projection = Builders<Captain>.Projection
                            .Include(c => c.AccountStatus)
                            .Include(c => c.Uid)
                            .Include(c => c.Token)
                            .Include(c => c.Language)
                            .Include(c => c.EnableNotifications);*/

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

            if (EditCaptainViewModel.SendCaptainDataToTga)
            {
                TGAApiResponse tGAApiResponse = await tgaService.RegisterCaptain(captain);

                if (tGAApiResponse?.Success != true || tGAApiResponse.ResultCode != "success")
                {
                    string errorMessage = string.Format(localizer["errorFromTGA"], await JsonConvertUtils.SerializeAsync(tGAApiResponse.Result));

                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                        { new("errorFromTGA", errorMessage) }
                    };
                }

                tGAApiResponse = await tgaService.RegisterVehicle(captain);

                if (tGAApiResponse?.Success != true || tGAApiResponse.ResultCode != "success")
                {
                    string errorMessage = string.Format(localizer["errorFromTGA"], await JsonConvertUtils.SerializeAsync(tGAApiResponse.Result));

                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                        { new("errorFromTGA", errorMessage) }
                    };
                }

                return new JsonResult(response);
            }

            if (EditCaptainViewModel.DeleteCaptainFromTga)
            {
                TGAApiResponse tGAApiResponse = await tgaService.DeleteCaptain(captain);

                if (tGAApiResponse?.Success != true || tGAApiResponse.ResultCode != "success")
                {
                    string errorMessage = string.Format(localizer["errorFromTGA"], await JsonConvertUtils.SerializeAsync(tGAApiResponse.Result));

                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                        { new("errorFromTGA", errorMessage) }
                    };
                }

                tGAApiResponse = await tgaService.DeleteVehicle(captain);

                if (tGAApiResponse?.Success != true || tGAApiResponse.ResultCode != "success")
                {
                    string errorMessage = string.Format(localizer["errorFromTGA"], await JsonConvertUtils.SerializeAsync(tGAApiResponse.Result));

                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                        { new("errorFromTGA", errorMessage) }
                    };
                }

                return new JsonResult(response);
            }

            Captain updatedCaptain = operationResult.Data as Captain;

            if (EditCaptainViewModel.SendCaptainToCITC)
            {
                if (updatedCaptain.CreatedAtCITCDate == null)
                {
                    await citcService.CreateDriver(updatedCaptain);
                }
                else if (updatedCaptain.UpdatedAtCITCDate == null)
                {
                    await citcService.EditDriver(updatedCaptain);
                }
            }

            response.Result = true;

            if (captain.AccountStatus == EditCaptainViewModel.AccountStatus)
            {
                return new JsonResult(response);
            }

            if (updatedCaptain == null || (!updatedCaptain.EnableNotifications && string.IsNullOrWhiteSpace(updatedCaptain.Token)))
            {
                return new JsonResult(response);
            }

            string accountStatusMessage;

            switch (updatedCaptain.AccountStatus)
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
                { Notifications.Uid, updatedCaptain.Uid.ToString() }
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

            BackgroundJob.Enqueue(() => notificationStorage.AddNotificationToCaptain(updatedCaptain.Id, appNotification));

            NotificationPayload notificationPayload;

            if (updatedCaptain.Language == Application.EnglishLanguage)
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

            BackgroundJob.Enqueue(() => notificationService.NotifyCaptainAsync(notificationPayload, dataPayload, updatedCaptain.Token, null, null));

            return new JsonResult(response);
        }

        public async Task<JsonResult> OnGetCITCRegions([FromServices] CITCService citcService, [FromQuery] string search, [FromQuery] string id = null)
        {
            return await lookupCITCData(citcService, CITCService.RegionsListEndpoint, search, id);
        }

        public async Task<JsonResult> OnGetCITCCities([FromServices] CITCService citcService,
            [FromQuery] string search, [FromQuery] string regionId, [FromQuery] string id)
        {
            if (string.IsNullOrWhiteSpace(regionId))
            {
                return new JsonResult("[]");
            }

            CITCApiResponse<List<CITCDataItem>> apiResponse = await citcService.LookupCities(regionId);

            if (apiResponse == null || !apiResponse.Status)
            {
                return new JsonResult("[]");
            }

            List<CITCDataItem> cities;

            if (!string.IsNullOrWhiteSpace(id))
            {
                cities = apiResponse.Data.Where(c => c.Id == id).ToList();
            }
            else if (!string.IsNullOrEmpty(search))
            {
                cities = apiResponse.Data.Where(c => c.NameAr.Contains(search)
                    || c.NameEn.Contains(search, StringComparison.InvariantCultureIgnoreCase)).ToList();
            }
            else
            {
                cities = apiResponse.Data;
            }

            return new JsonResult(cities);
        }

        public async Task<JsonResult> OnGetCITCIdentityTypes([FromServices] CITCService citcService, [FromQuery] string search, [FromQuery] string id = null)
        {
            return await lookupCITCData(citcService, CITCService.IdentityTypesListEndpoint, search, id);
        }

        public async Task<JsonResult> OnGetCITCCarTypes([FromServices] CITCService citcService, [FromQuery] string search, [FromQuery] string id = null)
        {
            return await lookupCITCData(citcService, CITCService.CarTypesListEndpoint, search, id);
        }

        private async Task<JsonResult> lookupCITCData(CITCService citcService, string endpoint, string search, string id)
        {
            CITCApiResponse<List<CITCDataItem>> apiResponse = await citcService.LookupData(endpoint);

            if (apiResponse == null || !apiResponse.Status)
            {
                return new JsonResult("[]");
            }

            List<CITCDataItem> regions;

            if (!string.IsNullOrWhiteSpace(id))
            {
                regions = apiResponse.Data.Where(r => r.Id == id).ToList();
            }
            else if (!string.IsNullOrEmpty(search))
            {
                regions = apiResponse.Data.Where(r => r.NameAr.Contains(search)
                    || r.NameEn.Contains(search, StringComparison.InvariantCultureIgnoreCase)).ToList();
            }
            else
            {
                regions = apiResponse.Data;
            }

            return new JsonResult(regions);
        }
    }
}
