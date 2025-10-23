using HumHum.Backend.Interfaces;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins;
using System;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class AppService : IAppService
    {
        private readonly IRedisStorageRepository settingsRepository;

        public AppService(IRedisStorageRepository settingsRepository)
        {
            this.settingsRepository = settingsRepository;
        }

        public async Task<bool> CheckAppVerionAsync(App application, int appVersion)
        {
            bool result = true;
            int allowableAppVersion = -1;
            DateTime? allowableDate = null;

            switch (application)
            {
                case App.AndroidCaptainApp:
                    allowableAppVersion = (int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.AndroidCaptainAppVersion), 0);
                    allowableDate = await settingsRepository.GetDateTimeAsync(nameof(SettingsViewModel.AndroidCaptainAppDate));
                    break;
                case App.AndroidClientApp:
                    allowableAppVersion = (int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.AndroidClientAppVersion), 0);
                    allowableDate = await settingsRepository.GetDateTimeAsync(nameof(SettingsViewModel.AndroidClientAppDate));
                    break;
                case App.iOSCaptainApp:
                    allowableAppVersion = (int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.iOSCaptainAppVersion), 0);
                    allowableDate = await settingsRepository.GetDateTimeAsync(nameof(SettingsViewModel.iOSCaptainAppDate));
                    break;
                case App.iOSClientApp:
                    allowableAppVersion = (int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.iOSClientAppVersion), 0);
                    allowableDate = await settingsRepository.GetDateTimeAsync(nameof(SettingsViewModel.iOSClientAppDate));
                    break;
            }

            if (allowableAppVersion != -1 && allowableDate.HasValue)
            {
                result = !(appVersion < allowableAppVersion && DateTime.UtcNow > allowableDate);
            }

            return result;
        }
    }
}
