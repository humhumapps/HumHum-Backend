using HumHum.Backend.ApiModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Admins;
using Microsoft.Extensions.Localization;
using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class SmsVerificationService : ISmsVerificationService
    {
        private readonly IRedisDatabaseRepository redis;
        private readonly IRedisStorageRepository settingsRepository;
        private readonly IEncryptionService encryptionService;
        private readonly IStringLocalizer<SharedResource> localizer;
        private readonly ISmsService smsService;

        public SmsVerificationService(IRedisDatabaseRepository redis, IRedisStorageRepository settingsRepository,
            IEncryptionService encryptionService, IStringLocalizer<SharedResource> localizer,
            ISmsService smsService)
        {
            this.redis = redis;
            this.settingsRepository = settingsRepository;
            this.encryptionService = encryptionService;
            this.localizer = localizer;
            this.smsService = smsService;
        }

        public async Task<ApiResponse> SendCaptainVerificationAsync(string mobileNumber, string deviceId)
        {
            ApiResponse apiResponse = await sendVerificationAsync("captain", mobileNumber, deviceId);

            return apiResponse;
        }

        public async Task<ApiResponse> SendClientVerificationAsync(string mobileNumber, string deviceId)
        {
            ApiResponse apiResponse = await sendVerificationAsync("client", mobileNumber, deviceId);

            return apiResponse;
        }

        public async Task<ApiResponse> SendEmployeeVerificationAsync(string mobileNumber, string deviceId)
        {
            ApiResponse apiResponse = await sendVerificationAsync("employee", mobileNumber, deviceId);

            return apiResponse;
        }

        private async Task<ApiResponse> sendVerificationAsync(string accountType, string mobileNumber, string deviceId)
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
                    Messages = new() { localizer["errorSmsLimit"] }
                };

                return apiResponse;
            }

            bool isSent;
            string verificationCode;

            bool isExcludedMobileNumber = Application.ExcludedMobileNumbers?.Any(exclusion => mobileNumber == exclusion) ?? false;

            if (isExcludedMobileNumber)
            {
                isSent = true;
                verificationCode = "1111";
            }
            else
            {
                verificationCode = await encryptionService.GenerateRandomSerialAsync(true, 4);

                string message = string.Format(localizer["verificationSMS"], verificationCode);

                bool isArabic = Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName == Application.ArabicLanguage;

                isSent = await smsService.SendSmsAsync(mobileNumber, message, isArabic);
            }

            /*            bool isSent = true;
                        string verificationCode = "1111";*/

            if (isSent)
            {
                var transaction = redis.Database.CreateTransaction();

                _ = transaction.StringIncrementAsync(numberOfRetriesKey);
                _ = transaction.KeyExpireAsync(numberOfRetriesKey, TimeSpan.FromHours(verificationBlockPeriod));

                string verificationCodeKey = string.Format(CultureInfo.InvariantCulture, "{0}_{1}_verification_code", accountType, mobileNumber);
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
