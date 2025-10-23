using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Clients;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Admins;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using MongoDB.Driver;
using StackExchange.Redis;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Clients.Controllers
{
    [Area("Clients")]
    public class GeneralController : Controller
    {
        [HttpGet]
        public async Task<JsonResult> GetSettings([FromServices] IRedisStorageRepository repository,
            [FromServices] IStringLocalizer<BackgroundServicesResources> localizer,
            [FromServices] IConfiguration configuration)
        {
            RedisKey[] keys = new RedisKey[]
            {
                nameof(SettingsViewModel.AndroidClientAppVersion),
                nameof(SettingsViewModel.AndroidClientAppDate),
                nameof(SettingsViewModel.iOSClientAppVersion),
                nameof(SettingsViewModel.iOSClientAppDate),
                nameof(SettingsViewModel.AddressPickerTimeLimit),
                nameof(SettingsViewModel.ArabicTermsAndConditions),
                nameof(SettingsViewModel.ArabicPrivacyPolicy),
                nameof(SettingsViewModel.EnglishTermsAndConditions),
                nameof(SettingsViewModel.EnglishPrivacyPolicy),
                nameof(SettingsViewModel.ActivateFastShippingService),
                nameof(SettingsViewModel.AllowMultipleDiscounts),
                nameof(SettingsViewModel.SmsVerificationResendTime),
                nameof(SettingsViewModel.ActivateComingSoonMode),
                nameof(SettingsViewModel.ComingSoonArabicTitle),
                nameof(SettingsViewModel.ComingSoonEnglishTitle),
                nameof(SettingsViewModel.ComingSoonArabicMessage),
                nameof(SettingsViewModel.ComingSoonEnglishMessage),
                nameof(SettingsViewModel.ComingSoonModeDate),
                nameof(SettingsViewModel.ComingSoonImage),
            };

            IDictionary<RedisKey, RedisValue> settingsValues = await repository.GetRedisValuesAsync(keys);

            ClientsAppSettings model = new ClientsAppSettings()
            {
                AndroidAppVersion = (int)settingsValues[nameof(SettingsViewModel.AndroidClientAppVersion)].GetValueOrDefault(0),
                AndroidAppDate = settingsValues[nameof(SettingsViewModel.AndroidClientAppDate)].GetDateTimeValueOrDefault(null),
                iOSAppVersion = (int)settingsValues[nameof(SettingsViewModel.iOSClientAppVersion)].GetValueOrDefault(0),
                iOSAppDate = settingsValues[nameof(SettingsViewModel.iOSClientAppDate)].GetDateTimeValueOrDefault(null),
                AddressPickerTimeLimit = (int)settingsValues[nameof(SettingsViewModel.AddressPickerTimeLimit)].GetValueOrDefault(60),
                ArabicTermsAndConditions = settingsValues[nameof(SettingsViewModel.ArabicTermsAndConditions)].GetValueOrDefault(""),
                ArabicPrivacyPolicy = settingsValues[nameof(SettingsViewModel.ArabicPrivacyPolicy)].GetValueOrDefault(""),
                EnglishTermsAndConditions = settingsValues[nameof(SettingsViewModel.EnglishTermsAndConditions)].GetValueOrDefault(""),
                EnglishPrivacyPolicy = settingsValues[nameof(SettingsViewModel.EnglishPrivacyPolicy)].GetValueOrDefault(""),
                OutdatedAppArabicMessage = localizer["outdatedAppMessageAr"],
                OutdatedAppEnglishMessage = localizer["outdatedAppMessageEn"],
                IOSAppUrl = configuration["ClientiOSAppUrl"],
                ActivateFastShippingService = (bool)settingsValues[nameof(SettingsViewModel.ActivateFastShippingService)].GetValueOrDefault(false),
                AllowMultipleDiscounts = (bool)settingsValues[nameof(SettingsViewModel.AllowMultipleDiscounts)].GetValueOrDefault(false),
                SmsVerificationResendTime = (int)settingsValues[nameof(SettingsViewModel.SmsVerificationResendTime)].GetValueOrDefault(120),
                ActivateComingSoonMode = (bool)settingsValues[nameof(SettingsViewModel.ActivateComingSoonMode)].GetValueOrDefault(false),
                ComingSoonArabicTitle = settingsValues[nameof(SettingsViewModel.ComingSoonArabicTitle)].GetValueOrDefault(""),
                ComingSoonEnglishTitle = settingsValues[nameof(SettingsViewModel.ComingSoonEnglishTitle)].GetValueOrDefault(""),
                ComingSoonArabicMessage = settingsValues[nameof(SettingsViewModel.ComingSoonArabicMessage)].GetValueOrDefault(RedisValue.Null),
                ComingSoonEnglishMessage = settingsValues[nameof(SettingsViewModel.ComingSoonEnglishMessage)].GetValueOrDefault(RedisValue.Null),
                ComingSoonModeDate = settingsValues[nameof(SettingsViewModel.ComingSoonModeDate)].GetDateTimeValueOrDefault(null),
                ComingSoonImage = settingsValues[nameof(SettingsViewModel.ComingSoonImage)].GetValueOrDefault(RedisValue.Null),
            };

            ApiResponse apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = model
            };

            return new JsonResult(apiResponse);
        }

        [HttpGet]
        public async Task<JsonResult> GetAdvertisements([FromServices] IDatabaseRepository<Advertisement> repository)
        {
            SortDefinition<Advertisement> sort = Builders<Advertisement>.Sort.Ascending(a => a.Position);

            List<Advertisement> advertisements = await repository.GetAllAsync(sort: sort);

            ApiResponse apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                ArrayData = advertisements
            };

            return new JsonResult(apiResponse);
        }
    }
}
