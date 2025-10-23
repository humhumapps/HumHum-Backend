using Hangfire;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Admins.Pages
{
    public class SettingsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IRedisStorageRepository repository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [BindProperty]
        public SettingsViewModel ViewModel { get; set; }

        [BindProperty]
        public IFormFile ComingSoonImageFile { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public SettingsModel(IDatabaseRepository<Admin> adminsRepository,
            IRedisStorageRepository repository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.repository = repository;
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

            bool? isAuthorized = Admin?.IsAuthorized(Admin.SettingsPermission);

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

            IDictionary<RedisKey, RedisValue> settings = await repository.GetRedisValuesAsync(SettingsViewModel.GetAllKeys());

            ViewModel = new SettingsViewModel()
            {
                AutomaticCaptainsApproval = (bool)settings[nameof(SettingsViewModel.AutomaticCaptainsApproval)].GetValueOrDefault(false),

                AutomaticCaptainsPayouts = (bool)settings[nameof(SettingsViewModel.AutomaticCaptainsPayouts)].GetValueOrDefault(true),

                ActivateFreeCaptainsDay = (bool)settings[nameof(SettingsViewModel.ActivateFreeCaptainsDay)].GetValueOrDefault(false),

                CaptainsFreeDayOfWeek = (DayOfWeek?)(int?)settings[nameof(SettingsViewModel.CaptainsFreeDayOfWeek)].GetValueOrDefault(RedisValue.Null),

                ActivateAutomaticCaptainsAccountsClosing = (bool)settings[nameof(SettingsViewModel.ActivateAutomaticCaptainsAccountsClosing)].GetValueOrDefault(false),

                CaptainsAccountsClosingDayOfWeek = (DayOfWeek?)(int?)settings[nameof(SettingsViewModel.CaptainsAccountsClosingDayOfWeek)].GetValueOrDefault(RedisValue.Null),

                CaptainsAccountsClosingTime = settings[nameof(SettingsViewModel.CaptainsAccountsClosingTime)].GetDateTimeValueOrDefault(null),

                CaptainFeesLimit = settings[nameof(SettingsViewModel.CaptainFeesLimit)].GetDecimalValueOrDefault(50),

                CaptainPerOrderCommissionType = (AmountType)(int)settings[nameof(SettingsViewModel.CaptainPerOrderCommissionType)].GetValueOrDefault((int)AmountType.Percentage),

                CaptainPerOrderCommission = settings[nameof(SettingsViewModel.CaptainPerOrderCommission)].GetDecimalValueOrDefault(10),

                StorePerOrderCommissionType = (AmountType)(int)settings[nameof(SettingsViewModel.StorePerOrderCommissionType)].GetValueOrDefault((int)AmountType.Percentage),

                StorePerOrderCommission = settings[nameof(SettingsViewModel.StorePerOrderCommission)].GetDecimalValueOrDefault(8),

                ServiceFeesType = (AmountType)(int)settings[nameof(SettingsViewModel.ServiceFeesType)].GetValueOrDefault((int)AmountType.Percentage),

                ServiceFees = settings[nameof(SettingsViewModel.ServiceFees)].GetDecimalValueOrDefault(10),

                VatPercentage = settings[nameof(SettingsViewModel.VatPercentage)].GetDecimalValueOrDefault(15),

                CaptainsDispatchingDistance = (int)settings[nameof(SettingsViewModel.CaptainsDispatchingDistance)].GetValueOrDefault(1000),

                CaptainsDispatchingDistanceIncrease = (int)settings[nameof(SettingsViewModel.CaptainsDispatchingDistanceIncrease)].GetValueOrDefault(0),

                DispatchingRetries = (int)settings[nameof(SettingsViewModel.DispatchingRetries)].GetValueOrDefault(3),

                CaptainsResponseTimeout = (int)settings[nameof(SettingsViewModel.CaptainsResponseTimeout)].GetValueOrDefault(20),

                CaptainLocationUpdateInterval = (int)settings[nameof(SettingsViewModel.CaptainLocationUpdateInterval)].GetValueOrDefault(20),

                CaptainLastLocationUpdateLimit = (int)settings[nameof(SettingsViewModel.CaptainLastLocationUpdateLimit)].GetValueOrDefault(30),

                OrderRetriesTimeInterval = (int)settings[nameof(SettingsViewModel.OrderRetriesTimeInterval)].GetValueOrDefault(10),

                OrderDispatchingTimeout = (int)settings[nameof(SettingsViewModel.OrderDispatchingTimeout)].GetValueOrDefault(15),

                DeliveryInitialPrice = settings[nameof(SettingsViewModel.DeliveryInitialPrice)].GetDecimalValueOrDefault(15),

                DeliveryInitialDistance = (int)settings[nameof(SettingsViewModel.DeliveryInitialDistance)].GetValueOrDefault(8000),

                DeliveryPricePerKilometer = settings[nameof(SettingsViewModel.DeliveryPricePerKilometer)].GetDecimalValueOrDefault(1),

                StoresSearchDistance = (int)settings[nameof(SettingsViewModel.StoresSearchDistance)].GetValueOrDefault(15000),

                NearbyPickUpSearchDistance = (int)settings[nameof(SettingsViewModel.NearbyPickUpSearchDistance)].GetValueOrDefault(500),

                NearbyDropOffSearchDistance = (int)settings[nameof(SettingsViewModel.NearbyDropOffSearchDistance)].GetValueOrDefault(1000),

                ActivateFastShippingService = (bool)settings[nameof(SettingsViewModel.ActivateFastShippingService)].GetValueOrDefault(false),

                AllowMultipleDiscounts = (bool)settings[nameof(SettingsViewModel.AllowMultipleDiscounts)].GetValueOrDefault(false),

                AllowSendingOrdersDataToTGA = (bool)settings[nameof(SettingsViewModel.AllowSendingOrdersDataToTGA)].GetValueOrDefault(false),

                AllowSendingOrdersToCITC = (bool)settings[nameof(SettingsViewModel.AllowSendingOrdersToCITC)].GetValueOrDefault(false),

                ClientOngoingOrdersLimit = (int)settings[nameof(SettingsViewModel.ClientOngoingOrdersLimit)].GetValueOrDefault(2),

                AndroidClientAppVersion = (int)settings[nameof(SettingsViewModel.AndroidClientAppVersion)].GetValueOrDefault(0),

                AndroidClientAppDate = settings[nameof(SettingsViewModel.AndroidClientAppDate)].GetDateTimeValueOrDefault(null),

                iOSClientAppVersion = (int)settings[nameof(SettingsViewModel.iOSClientAppVersion)].GetValueOrDefault(0),

                iOSClientAppDate = settings[nameof(SettingsViewModel.iOSClientAppDate)].GetDateTimeValueOrDefault(null),

                AndroidCaptainAppVersion = (int)settings[nameof(SettingsViewModel.AndroidCaptainAppVersion)].GetValueOrDefault(0),

                AndroidCaptainAppDate = settings[nameof(SettingsViewModel.AndroidCaptainAppDate)].GetDateTimeValueOrDefault(null),

                iOSCaptainAppVersion = (int)settings[nameof(SettingsViewModel.iOSCaptainAppVersion)].GetValueOrDefault(0),

                iOSCaptainAppDate = settings[nameof(SettingsViewModel.iOSCaptainAppDate)].GetDateTimeValueOrDefault(null),

                AndroidEmployeeAppVersion = (int)settings[nameof(SettingsViewModel.AndroidEmployeeAppVersion)].GetValueOrDefault(0),

                AndroidEmployeeAppDate = settings[nameof(SettingsViewModel.AndroidEmployeeAppDate)].GetDateTimeValueOrDefault(null),

                iOSEmployeeAppVersion = (int)settings[nameof(SettingsViewModel.iOSEmployeeAppVersion)].GetValueOrDefault(0),

                iOSEmployeeAppDate = settings[nameof(SettingsViewModel.iOSCaptainAppDate)].GetDateTimeValueOrDefault(null),

                AddressPickerTimeLimit = (int)settings[nameof(SettingsViewModel.AddressPickerTimeLimit)].GetValueOrDefault(60),

                ActivateComingSoonMode = (bool)settings[nameof(SettingsViewModel.ActivateComingSoonMode)].GetValueOrDefault(false),

                ComingSoonArabicTitle = settings[nameof(SettingsViewModel.ComingSoonArabicTitle)].GetValueOrDefault(""),

                ComingSoonEnglishTitle = settings[nameof(SettingsViewModel.ComingSoonEnglishTitle)].GetValueOrDefault(""),

                ComingSoonArabicMessage = settings[nameof(SettingsViewModel.ComingSoonArabicMessage)].GetValueOrDefault(""),

                ComingSoonEnglishMessage = settings[nameof(SettingsViewModel.ComingSoonEnglishMessage)].GetValueOrDefault(""),

                ComingSoonModeDate = settings[nameof(SettingsViewModel.ComingSoonModeDate)].GetDateTimeValueOrDefault(null),

                ComingSoonImage = settings[nameof(SettingsViewModel.ComingSoonImage)].GetValueOrDefault(""),

                ArabicTermsAndConditions = settings[nameof(SettingsViewModel.ArabicTermsAndConditions)].GetValueOrDefault(""),

                ArabicPrivacyPolicy = settings[nameof(SettingsViewModel.ArabicPrivacyPolicy)].GetValueOrDefault(""),

                EnglishTermsAndConditions = settings[nameof(SettingsViewModel.EnglishTermsAndConditions)].GetValueOrDefault(""),

                EnglishPrivacyPolicy = settings[nameof(SettingsViewModel.EnglishPrivacyPolicy)].GetValueOrDefault(""),
            };

            return Page();
        }

        public async Task<JsonResult> OnPost([FromServices] IServiceProvider serviceProvider,
            [FromServices] IDatabaseRepository<Admin> adminsRepository,
            [FromServices] IFilesService filesService,
            [FromServices] IStorageService storageService,
            [FromServices] ICaptainsAccountsService captainsAccountsService,
            [FromServices] ILogger<SettingsModel> logger)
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

            string comingSoonImageUrl;

            if (ComingSoonImageFile != null)
            {
                string fileId = "coming-soon-image";

                string fileName = filesService.CreateFileName(fileId, ComingSoonImageFile);

                (bool result, string url) uploadResult = await storageService
                    .StoreFileAsync(storageService.GetConfiguration().StaticFilesContainer, fileName, ComingSoonImageFile);

                if (!uploadResult.result)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                        { nameof(ComingSoonImageFile) , localizer["errorUploadComingSoonImage"].Value }
                    };

                    return new JsonResult(response);
                }

                comingSoonImageUrl = uploadResult.url;
            }
            else
            {
                comingSoonImageUrl = ViewModel.ComingSoonImage;
            }

            KeyValuePair<RedisKey, RedisValue>[] values = new KeyValuePair<RedisKey, RedisValue>[]
            {
                new(nameof(SettingsViewModel.AutomaticCaptainsApproval), ViewModel.AutomaticCaptainsApproval),
                new(nameof(SettingsViewModel.AutomaticCaptainsPayouts), ViewModel.AutomaticCaptainsPayouts),
                new(nameof(SettingsViewModel.ActivateFreeCaptainsDay), ViewModel.ActivateFreeCaptainsDay),
                new(nameof(SettingsViewModel.CaptainsFreeDayOfWeek), (int?)ViewModel.CaptainsFreeDayOfWeek),
                new(nameof(SettingsViewModel.ActivateAutomaticCaptainsAccountsClosing), ViewModel.ActivateAutomaticCaptainsAccountsClosing),
                new(nameof(SettingsViewModel.CaptainsAccountsClosingDayOfWeek), (int?)ViewModel.CaptainsAccountsClosingDayOfWeek),
                new(nameof(SettingsViewModel.CaptainsAccountsClosingTime), ViewModel.CaptainsAccountsClosingTime.ToRedisValue()),
                new(nameof(SettingsViewModel.CaptainFeesLimit), ViewModel.CaptainFeesLimit.ToRedisValue()),
                new(nameof(SettingsViewModel.CaptainPerOrderCommissionType), (int)ViewModel.CaptainPerOrderCommissionType),
                new(nameof(SettingsViewModel.CaptainPerOrderCommission), ViewModel.CaptainPerOrderCommission.ToRedisValue()),
                new(nameof(SettingsViewModel.StorePerOrderCommissionType), (int)ViewModel.StorePerOrderCommissionType),
                new(nameof(SettingsViewModel.StorePerOrderCommission), ViewModel.StorePerOrderCommission.ToRedisValue()),
                new(nameof(SettingsViewModel.ServiceFeesType), (int)ViewModel.ServiceFeesType),
                new(nameof(SettingsViewModel.ServiceFees), ViewModel.ServiceFees.ToRedisValue()),
                new(nameof(SettingsViewModel.VatPercentage), ViewModel.VatPercentage.ToRedisValue()),
                new(nameof(SettingsViewModel.CaptainsDispatchingDistance), ViewModel.CaptainsDispatchingDistance),
                new(nameof(SettingsViewModel.CaptainsDispatchingDistanceIncrease), ViewModel.CaptainsDispatchingDistanceIncrease),
                new(nameof(SettingsViewModel.DispatchingRetries), ViewModel.DispatchingRetries),
                new(nameof(SettingsViewModel.CaptainsResponseTimeout), ViewModel.CaptainsResponseTimeout),
                new(nameof(SettingsViewModel.CaptainLocationUpdateInterval), ViewModel.CaptainLocationUpdateInterval),
                new(nameof(SettingsViewModel.CaptainLastLocationUpdateLimit), ViewModel.CaptainLastLocationUpdateLimit),
                new(nameof(SettingsViewModel.OrderRetriesTimeInterval), ViewModel.OrderRetriesTimeInterval),
                new(nameof(SettingsViewModel.OrderDispatchingTimeout), ViewModel.OrderDispatchingTimeout),
                new(nameof(SettingsViewModel.DeliveryInitialPrice), ViewModel.DeliveryInitialPrice.ToRedisValue()),
                new(nameof(SettingsViewModel.DeliveryInitialDistance), ViewModel.DeliveryInitialDistance),
                new(nameof(SettingsViewModel.DeliveryPricePerKilometer), ViewModel.DeliveryPricePerKilometer.ToRedisValue()),
                new(nameof(SettingsViewModel.StoresSearchDistance), ViewModel.StoresSearchDistance),
                new(nameof(SettingsViewModel.NearbyPickUpSearchDistance), ViewModel.NearbyPickUpSearchDistance),
                new(nameof(SettingsViewModel.NearbyDropOffSearchDistance), ViewModel.NearbyDropOffSearchDistance),
                new(nameof(SettingsViewModel.ActivateFastShippingService), ViewModel.ActivateFastShippingService),
                new(nameof(SettingsViewModel.AllowMultipleDiscounts), ViewModel.AllowMultipleDiscounts),
                new(nameof(SettingsViewModel.AllowSendingOrdersDataToTGA), ViewModel.AllowSendingOrdersDataToTGA),
                new(nameof(SettingsViewModel.AllowSendingOrdersToCITC), ViewModel.AllowSendingOrdersToCITC),
                new(nameof(SettingsViewModel.ClientOngoingOrdersLimit), ViewModel.ClientOngoingOrdersLimit),
                new(nameof(SettingsViewModel.AndroidClientAppVersion), ViewModel.AndroidClientAppVersion),
                new(nameof(SettingsViewModel.AndroidClientAppDate), ViewModel.AndroidClientAppDate.ToRedisValue()),
                new(nameof(SettingsViewModel.iOSClientAppVersion), ViewModel.iOSClientAppVersion),
                new(nameof(SettingsViewModel.iOSClientAppDate), ViewModel.iOSClientAppDate.ToRedisValue()),
                new(nameof(SettingsViewModel.AndroidCaptainAppVersion), ViewModel.AndroidCaptainAppVersion),
                new(nameof(SettingsViewModel.AndroidCaptainAppDate), ViewModel.AndroidCaptainAppDate.ToRedisValue()),
                new(nameof(SettingsViewModel.iOSCaptainAppVersion), ViewModel.iOSCaptainAppVersion),
                new(nameof(SettingsViewModel.iOSCaptainAppDate), ViewModel.iOSCaptainAppDate.ToRedisValue()),
                new(nameof(SettingsViewModel.AndroidEmployeeAppVersion), ViewModel.AndroidEmployeeAppVersion),
                new(nameof(SettingsViewModel.AndroidEmployeeAppDate), ViewModel.AndroidEmployeeAppDate.ToRedisValue()),
                new(nameof(SettingsViewModel.iOSEmployeeAppVersion), ViewModel.iOSEmployeeAppVersion),
                new(nameof(SettingsViewModel.iOSEmployeeAppDate), ViewModel.iOSEmployeeAppDate.ToRedisValue()),
                new(nameof(SettingsViewModel.AddressPickerTimeLimit), ViewModel.AddressPickerTimeLimit),
                new(nameof(SettingsViewModel.ActivateComingSoonMode), ViewModel.ActivateComingSoonMode),
                new(nameof(SettingsViewModel.ComingSoonArabicTitle), ViewModel.ComingSoonArabicTitle ?? ""),
                new(nameof(SettingsViewModel.ComingSoonEnglishTitle), ViewModel.ComingSoonEnglishTitle ?? ""),
                new(nameof(SettingsViewModel.ComingSoonArabicMessage), ViewModel.ComingSoonArabicMessage ?? ""),
                new(nameof(SettingsViewModel.ComingSoonEnglishMessage), ViewModel.ComingSoonEnglishMessage ?? ""),
                new(nameof(SettingsViewModel.ComingSoonModeDate), ViewModel.ComingSoonModeDate.ToRedisValue()),
                new(nameof(SettingsViewModel.ComingSoonImage), comingSoonImageUrl ?? ""),
                new(nameof(SettingsViewModel.ArabicTermsAndConditions), ViewModel.ArabicTermsAndConditions),
                new(nameof(SettingsViewModel.ArabicPrivacyPolicy), ViewModel.ArabicPrivacyPolicy),
                new(nameof(SettingsViewModel.EnglishTermsAndConditions), ViewModel.EnglishTermsAndConditions),
                new(nameof(SettingsViewModel.EnglishPrivacyPolicy), ViewModel.EnglishPrivacyPolicy)
            };

            bool result = await repository.SetRedisValuesAsync(values);

            if (!result)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { nameof(ViewModel.AdminPassword) , localizer["errorGeneral"].Value }
                };

                return new JsonResult(response);
            }

            response.Result = true;

            bool isAutomaticCaptainsAccountsClosingActive = ViewModel.ActivateAutomaticCaptainsAccountsClosing;

            if (!isAutomaticCaptainsAccountsClosingActive)
            {
                RecurringJobUtils.DeleteRecurringJob(Application.CaptainsAccountsJobId, logger);

                return new JsonResult(response);
            }

            DayOfWeek? closingDayOfWeek = ViewModel.CaptainsAccountsClosingDayOfWeek;

            if (closingDayOfWeek == null)
            {
                RecurringJobUtils.DeleteRecurringJob(Application.CaptainsAccountsJobId, logger);

                return new JsonResult(response);
            }

            DateTime? closingTime = ViewModel.CaptainsAccountsClosingTime;

            if (closingTime == null)
            {
                RecurringJobUtils.DeleteRecurringJob(Application.CaptainsAccountsJobId, logger);

                return new JsonResult(response);
            }

            TimeZoneInfo timeZone = TimeZoneInfo.FindSystemTimeZoneById(Application.LocalTimeZoneIdentifier);

            string cronExpression = Cron.Weekly(closingDayOfWeek.Value, closingTime.Value.Hour, closingTime.Value.Minute);

            RecurringJob.AddOrUpdate(Application.CaptainsAccountsJobId, () => captainsAccountsService.CheckCaptainsAccountsAsync(), cronExpression, timeZone);

            return new JsonResult(response);
        }
    }
}
