using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Employees;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Admins;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using StackExchange.Redis;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Partners.Controllers
{
    [Area("Partners")]
    public class GeneralController : Controller
    {
        [HttpGet]
        public async Task<JsonResult> GetSettings([FromServices] IRedisStorageRepository repository,
            [FromServices] IStringLocalizer<BackgroundServicesResources> localizer,
            [FromServices] IConfiguration configuration)
        {
            RedisKey[] keys = new RedisKey[]
            {
                nameof(SettingsViewModel.AndroidEmployeeAppVersion),
                nameof(SettingsViewModel.AndroidEmployeeAppDate),
                nameof(SettingsViewModel.iOSEmployeeAppVersion),
                nameof(SettingsViewModel.iOSEmployeeAppDate),
                nameof(SettingsViewModel.ArabicTermsAndConditions),
                nameof(SettingsViewModel.ArabicPrivacyPolicy),
                nameof(SettingsViewModel.EnglishTermsAndConditions),
                nameof(SettingsViewModel.EnglishPrivacyPolicy),
                nameof(SettingsViewModel.SmsVerificationResendTime),
            };

            IDictionary<RedisKey, RedisValue> settingsValues = await repository.GetRedisValuesAsync(keys);

            EmployeesAppSettings model = new EmployeesAppSettings()
            {
                AndroidAppVersion = (int)settingsValues[nameof(SettingsViewModel.AndroidEmployeeAppVersion)].GetValueOrDefault(0),
                AndroidAppDate = settingsValues[nameof(SettingsViewModel.AndroidEmployeeAppDate)].GetDateTimeValueOrDefault(null),
                iOSAppVersion = (int)settingsValues[nameof(SettingsViewModel.iOSEmployeeAppVersion)].GetValueOrDefault(0),
                iOSAppDate = settingsValues[nameof(SettingsViewModel.iOSEmployeeAppDate)].GetDateTimeValueOrDefault(null),
                ArabicTermsAndConditions = settingsValues[nameof(SettingsViewModel.ArabicTermsAndConditions)].GetValueOrDefault(""),
                ArabicPrivacyPolicy = settingsValues[nameof(SettingsViewModel.ArabicPrivacyPolicy)].GetValueOrDefault(""),
                EnglishTermsAndConditions = settingsValues[nameof(SettingsViewModel.EnglishTermsAndConditions)].GetValueOrDefault(""),
                EnglishPrivacyPolicy = settingsValues[nameof(SettingsViewModel.EnglishPrivacyPolicy)].GetValueOrDefault(""),
                OutdatedAppArabicMessage = localizer["outdatedAppMessageAr"],
                OutdatedAppEnglishMessage = localizer["outdatedAppMessageEn"],
                IOSAppUrl = configuration["PartneriOSAppUrl"],
                SmsVerificationResendTime = (int)settingsValues[nameof(SettingsViewModel.SmsVerificationResendTime)].GetValueOrDefault(120),
            };

            ApiResponse apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = model
            };

            return new JsonResult(apiResponse);
        }
    }
}
