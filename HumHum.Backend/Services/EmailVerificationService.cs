using HumHum.Backend.ApiModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Shared.Accounts;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using System;
using System.Globalization;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class EmailVerificationService : IEmailVerificationService
    {
        private readonly IRedisDatabaseRepository redis;
        private readonly IRedisStorageRepository settingsRepository;
        private readonly IEncryptionService encryptionService;
        private readonly IStringLocalizer<SharedResource> localizer;
        private readonly IEmailSender emailSender;
        private readonly ServerConfiguration serverConfiguration;

        public EmailVerificationService(IRedisDatabaseRepository redis,
            IRedisStorageRepository settingsRepository,
            IEncryptionService encryptionService,
            IStringLocalizer<SharedResource> localizer,
            IEmailSender emailSender,
            IOptions<ServerConfiguration> serverConfiguration)
        {
            this.redis = redis;
            this.settingsRepository = settingsRepository;
            this.encryptionService = encryptionService;
            this.localizer = localizer;
            this.emailSender = emailSender;
            this.serverConfiguration = serverConfiguration.Value;
        }

        public async Task<ApiResponse> SendManagerVerificationAsync(string email, string deviceId)
        {
            ApiResponse apiResponse = await sendVerificationAsync("manager", email, deviceId);

            return apiResponse;
        }

        private async Task<ApiResponse> sendVerificationAsync(string accountType, string email, string deviceId)
        {
            string numberOfRetriesKey = string.Format(CultureInfo.InvariantCulture, "{0}_{1}_retries", accountType, deviceId);

            var numberOfRetries = await redis.Database.StringGetAsync(numberOfRetriesKey);

            int verificationBlockPeriod = (int)await settingsRepository
                .GetRedisValueAsync(nameof(SettingsViewModel.SmsVerificationBlockPeriod), 6);

            if (numberOfRetries.IsNullOrEmpty)
            {
                await redis.Database.StringSetAsync(numberOfRetriesKey, 0, TimeSpan.FromHours(verificationBlockPeriod));
                numberOfRetries = 0;
            }

            int maximumVerificationRetries = (int)await settingsRepository
                .GetRedisValueAsync(nameof(SettingsViewModel.MaximumVerificationRetries), 10);

            int numberOfRetriesValue = (int)numberOfRetries;

            ApiResponse apiResponse;

            if (numberOfRetriesValue >= maximumVerificationRetries)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.ExceededSmsLimit,
                    Messages = new() { localizer["errorVerificationLimit"] }
                };

                return apiResponse;
            }

            string messageTitle = string.Format(localizer["accountVerificationTitle"], localizer["appName"]);

            string verificationCode = await encryptionService.GenerateRandomSerialAsync(true, 6);

            string messageSubtitle = string.Format(localizer["accountVerificationSubtitle"], verificationCode);

            string appLogoUrl = $"{serverConfiguration.WebsiteUrl}/images/logo.png";

            AccountVerificationEmailViewModel model = new AccountVerificationEmailViewModel()
            {
                Title = messageTitle,
                AppName = localizer["appName"],
                Subtitle = messageSubtitle,
                EmailIgnoreMessage = localizer["emailIgnoreMessage"],
                AppLogoUrl = appLogoUrl,
            };

            bool isSent = await emailSender.SendEmailAsync(email, "AccountVerification", model);

            if (isSent)
            {
                var transaction = redis.Database.CreateTransaction();

                _ = transaction.StringIncrementAsync(numberOfRetriesKey);
                _ = transaction.KeyExpireAsync(numberOfRetriesKey, TimeSpan.FromHours(verificationBlockPeriod));

                string verificationCodeKey = string.Format(CultureInfo.InvariantCulture, "{0}_{1}_verification_code", accountType, email);
                _ = transaction.StringSetAsync(verificationCodeKey, verificationCode, TimeSpan.FromHours(verificationBlockPeriod));

                bool isCommited = await transaction.ExecuteAsync();

                if (isCommited)
                {
                    apiResponse = new ApiResponse()
                    {
                        Error = false,
                        Code = ApiCodes.Success
                    };

                    return apiResponse;
                }
            }

            apiResponse = new ApiResponse()
            {
                Error = true,
                Code = ApiCodes.UnknownError,
                Messages = new() { localizer["errorGeneral"] }
            };

            return apiResponse;
        }
    }
}
