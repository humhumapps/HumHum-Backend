using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Shared.Captains;
using HumHum.Backend.ViewModels.Website;
using HumHum.Backend.ViewModels.Website.Captains;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using PhoneNumbers;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Website.Pages.Captains
{
    [ValidateGoogleReCaptcha]
    public class RegisterModel : PageModel
    {
        [FromQuery(Name = "companyId")]
        public string CompanyId { get; set; } = "";

        [BindProperty]
        public RegisterViewModel ViewModel { get; set; }

        public List<City> Cities { get; set; }

        public List<VehicleBrand> VehiclesBrands { get; set; }

        public List<CaptainDocumentCategory> DocumentsCategories { get; set; }

        private readonly IDatabaseRepository<CaptainDocumentCategory> documentsCategoriesRepository;
        private readonly IDatabaseRepository<City> citiesRepository;
        private readonly IDatabaseRepository<VehicleBrand> vehiclesBrandsRepository;

        public RegisterModel(IDatabaseRepository<CaptainDocumentCategory> documentsCategoriesRepository,
            IDatabaseRepository<City> citiesRepository,
            IDatabaseRepository<VehicleBrand> vehiclesBrandsRepository)
        {
            this.documentsCategoriesRepository = documentsCategoriesRepository;
            this.citiesRepository = citiesRepository;
            this.vehiclesBrandsRepository = vehiclesBrandsRepository;
        }

        public async Task<IActionResult> OnGet()
        {
            DocumentsCategories = await documentsCategoriesRepository.GetAllAsync();

            Cities = await citiesRepository.GetAllAsync();

            VehiclesBrands = await vehiclesBrandsRepository.GetAllAsync();

            return Page();
        }

        public async Task<JsonResult> OnPost([FromServices] IDatabaseRepository<Captain> captainsRepository,
            [FromServices] IDatabaseRepository<Company> companiesRepository,
            [FromServices] IServiceProvider serviceProvider,
            [FromServices] IRedisStorageRepository settingsRepository,
            [FromServices] IStorageService storageService, [FromServices] IFilesService filesService,
            [FromServices] IStringLocalizer<SharedResource> localizer)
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

            ObjectId cityId = new ObjectId(ViewModel.CityId);

            FilterDefinition<City> cityFilter = Builders<City>.Filter.Eq(c => c.Id, cityId);

            City city = await citiesRepository.GetOneAsync(cityFilter);

            if (city == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { nameof(ViewModel.CityId)  , localizer["errorCityNotFound"].Value }
                };

                return new JsonResult(response);
            }

            ObjectId? companyId = string.IsNullOrWhiteSpace(ViewModel.CompanyId) ? null :
                new ObjectId(ViewModel.CompanyId);

            if (companyId != null)
            {
                FilterDefinition<Company> companyFilter = Builders<Company>.Filter.Eq(c => c.Id, companyId.Value);

                Company company = await companiesRepository.GetOneAsync(companyFilter);

                if (company == null)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(RegisterViewModel.CompanyId), localizer["errorCompanyNotFound"].Value }
                };

                    return new JsonResult(response);
                }

                if (company.AccountType != CompanyAccountType.CaptainsCompany)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(RegisterViewModel.CompanyId)  , localizer["errorSelectCaptainsCompany"].Value }
                };

                    return new JsonResult(response);
                }
            }

            ObjectId? vehicleBrandId = string.IsNullOrWhiteSpace(ViewModel.VehicleBrandId) ? null : new ObjectId(ViewModel.VehicleBrandId);

            ObjectId? vehicleModelId = string.IsNullOrWhiteSpace(ViewModel.VehicleModelId) ? null : new ObjectId(ViewModel.VehicleModelId);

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
                    vehicleBrandData.ModelName = ViewModel.OtherVehicleModelName;
                }
            }
            else
            {
                vehicleBrandData.BrandName = ViewModel.OtherVehicleBrandName;
                vehicleBrandData.ModelName = ViewModel.OtherVehicleModelName;
            }

            List<IFormFile> files = Request.Form.Files?
                .Where(file => file.Name != nameof(ViewModel.ProfilePhoto))?.ToList() ?? new();

            DocumentsCategories = await documentsCategoriesRepository.GetAllAsync();

            bool isComplete = DocumentsCategories.All(category => files.Any(file => file.Name == category.Id.ToString()));

            if (!isComplete)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "captain-documents" , localizer["errorCaptainDocuments"].Value }
                };

                return new JsonResult(response);
            }

            List<CaptainDocument> captainDocuments = new List<CaptainDocument>();

            ObjectId captainId = ObjectId.GenerateNewId();

            foreach (CaptainDocumentCategory category in DocumentsCategories)
            {
                IFormFile file = files.FirstOrDefault(file => file.Name == category.Id.ToString());

                if (file == null)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                        { "captain-documents" , localizer["errorCaptainDocuments"].Value }
                    };

                    return new JsonResult(response);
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

            string fileName = filesService.CreateFileName(captainId.ToString(), ViewModel.ProfilePhoto);

            var uploadResult = await storageService.StoreFileAsync(storageService.GetConfiguration().CaptainsContainer,
                fileName, ViewModel.ProfilePhoto, true);

            if (!uploadResult.result)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                        { nameof(ViewModel.ProfilePhoto) , localizer["errorUploadProfilePhoto"].Value }
                    };

                return new JsonResult(response);
            }

            bool automaticallyActivateCaptain = (bool)await settingsRepository
                .GetRedisValueAsync(nameof(SettingsViewModel.AutomaticCaptainsApproval), false);

            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(ViewModel.MobileNumber, "SA");

            DateTime.SpecifyKind(ViewModel.Birthdate.Value, DateTimeKind.Utc);

            string vehicleNumber = $"{ViewModel.LicensePlateNumbers} {ViewModel.LicensePlateLetters}";

            Captain captain = new Captain()
            {
                Id = captainId,
                CityId = cityId,
                CompanyId = companyId,
                CurrentOrders = new List<ObjectId>(),
                Name = ViewModel.Name,
                Gender = ViewModel.Gender,
                MobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164),
                Email = ViewModel.Email?.ToLower(),
                Birthdate = ViewModel.Birthdate,
                Wallet = 0,
                OrdersCount = 0,
                Rating = 5,
                Availability = automaticallyActivateCaptain,
                ProfilePhoto = uploadResult.url,
                VerifiedMobileNumber = false,
                IdNumber = ViewModel.IdNumber,
                VehicleType = ViewModel.VehicleType,
                VehicleNumber = vehicleNumber,
                LicensePlateLetters = ViewModel.LicensePlateLetters,
                LicensePlateNumbers = ViewModel.LicensePlateNumbers,
                VehicleBrandData = vehicleBrandData,
                SequenceNumber = ViewModel.SequenceNumber,
                AccountStatus = automaticallyActivateCaptain ? AccountStatus.Active : AccountStatus.Pending,
                Documents = captainDocuments,
                Language = Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName,
                EnableNotifications = true,
                RegistrationDate = DateTime.UtcNow
            };

            var passwordHasher = new PasswordHasher<Captain>();

            string hashedPassword = await Task.Run(() => passwordHasher.HashPassword(captain, ViewModel.Password));

            captain.Password = hashedPassword;

            DatabaseOperationResult operationResult = await captainsRepository.InsertOneAsync(captain);

            if (operationResult.Result)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = true,
                    Message = localizer[automaticallyActivateCaptain ? "signedUpSuccess" : "signedUpSuccessPending"],
                    TargetArea = "Website",
                    TargetPage = "/Index"
                };

                response.Result = true;
                response.Url = Url.Page("/Message", messageModel);

                return new JsonResult(response);
            }
            else
            {
                MongoWriteException ex = operationResult.Error as MongoWriteException;

                string innerException = ex?.InnerException?.ToString() ?? "";
                KeyValuePair<string, string> errorMessage;

                if (innerException.IndexOf(Captain.MobileNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(ViewModel.MobileNumber), localizer["errorDuplicateCaptainMobileNumber"].Value);
                }
                else if (innerException.IndexOf(Captain.EmailUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(ViewModel.Email), localizer["errorDuplicateCaptainEmail"].Value);
                }
                else if (innerException.IndexOf(Captain.IdNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(ViewModel.IdNumber), localizer["errorDuplicateCaptainIdNumber"].Value);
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
    }
}
