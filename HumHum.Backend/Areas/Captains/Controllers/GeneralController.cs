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

namespace HumHum.Backend.ApiModels.Captains
{
    [Area("Captains")]
    public class GeneralController : Controller
    {
        [HttpGet]
        public async Task<JsonResult> GetSettings([FromServices] IRedisStorageRepository repository,
            [FromServices] IStringLocalizer<BackgroundServicesResources> localizer,
            [FromServices] IConfiguration configuration)
        {
            RedisKey[] keys = new RedisKey[]
            {
                nameof(SettingsViewModel.AndroidCaptainAppVersion),
                nameof(SettingsViewModel.AndroidCaptainAppDate),
                nameof(SettingsViewModel.iOSCaptainAppVersion),
                nameof(SettingsViewModel.iOSCaptainAppDate),
                nameof(SettingsViewModel.ArabicTermsAndConditions),
                nameof(SettingsViewModel.ArabicPrivacyPolicy),
                nameof(SettingsViewModel.EnglishTermsAndConditions),
                nameof(SettingsViewModel.EnglishPrivacyPolicy),
                nameof(SettingsViewModel.CaptainLocationUpdateInterval),
                nameof(SettingsViewModel.SmsVerificationResendTime),
            };

            IDictionary<RedisKey, RedisValue> settingsValues = await repository.GetRedisValuesAsync(keys);

            CaptainsAppSettings model = new CaptainsAppSettings()
            {
                AndroidAppVersion = (int)settingsValues[nameof(SettingsViewModel.AndroidCaptainAppVersion)].GetValueOrDefault(0),
                AndroidAppDate = settingsValues[nameof(SettingsViewModel.AndroidCaptainAppDate)].GetDateTimeValueOrDefault(null),
                iOSAppVersion = (int)settingsValues[nameof(SettingsViewModel.iOSCaptainAppVersion)].GetValueOrDefault(0),
                iOSAppDate = settingsValues[nameof(SettingsViewModel.iOSCaptainAppDate)].GetDateTimeValueOrDefault(null),
                ArabicTermsAndConditions = settingsValues[nameof(SettingsViewModel.ArabicTermsAndConditions)].GetValueOrDefault(""),
                ArabicPrivacyPolicy = settingsValues[nameof(SettingsViewModel.ArabicPrivacyPolicy)].GetValueOrDefault(""),
                EnglishTermsAndConditions = settingsValues[nameof(SettingsViewModel.EnglishTermsAndConditions)].GetValueOrDefault(""),
                EnglishPrivacyPolicy = settingsValues[nameof(SettingsViewModel.EnglishPrivacyPolicy)].GetValueOrDefault(""),
                OutdatedAppArabicMessage = localizer["outdatedAppMessageAr"],
                OutdatedAppEnglishMessage = localizer["outdatedAppMessageEn"],
                IOSAppUrl = configuration["CaptainiOSAppUrl"],
                CaptainLocationUpdateInterval = (int)settingsValues[nameof(SettingsViewModel.CaptainLocationUpdateInterval)].GetValueOrDefault(20),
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

        [HttpGet]
        public async Task<JsonResult> GetSignUpData([FromServices] IDatabaseRepository<City> citiesRepository,
            [FromServices] IDatabaseRepository<CaptainDocumentCategory> documentsRepository,
            [FromServices] IDatabaseRepository<VehicleBrand> vehicleBrandsRepository)
        {
            List<City> cities = await citiesRepository.GetAllAsync();

            SortDefinition<CaptainDocumentCategory> sort = Builders<CaptainDocumentCategory>.Sort.Ascending(cd => cd.Position);

            List<CaptainDocumentCategory> documentsCategories = await documentsRepository.GetAllAsync(sort: sort);

            List<VehicleBrand> vehiclesBrands = await vehicleBrandsRepository.GetAllAsync();

            CaptainSignUpDataModel model = new CaptainSignUpDataModel()
            {
                Cities = cities,
                DocumentsCategories = documentsCategories,
                VehiclesBrands = vehiclesBrands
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
