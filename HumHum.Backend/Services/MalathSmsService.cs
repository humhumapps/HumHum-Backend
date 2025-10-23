using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class MalathSmsService : ISmsService
    {
        private readonly IHttpClientFactory clientFactory;
        private readonly SmsConfiguration configuration;
        private readonly ILogger<MalathSmsService> logger;

        public MalathSmsService(IHttpClientFactory clientFactory, IOptions<SmsConfiguration> smsConfiguration,
            ILogger<MalathSmsService> logger)
        {
            this.clientFactory = clientFactory;
            this.configuration = smsConfiguration.Value;
            this.logger = logger;
        }

        /*        public async Task<bool> SendSmsAsync(string mobileNumber, string message, bool isArabic)
                {
                    await Task.Delay(3000);

                    return true;
                }*/

        public async Task<bool> SendSmsAsync(string mobileNumber, string message, bool isArabic)
        {
            bool result;
            try
            {
                string mobileNumberWithoutPlus = mobileNumber.Replace("+", "");

                string unicode, encodedMessage;

                if (isArabic)
                {
                    unicode = "U";
                    encodedMessage = toUnicode(message);
                }
                else
                {
                    unicode = "E";
                    encodedMessage = message;
                }

                string requestUrl = string.Format(CultureInfo.InvariantCulture, configuration.SmsGatewayUrl, configuration.Username,
                    configuration.Password, mobileNumberWithoutPlus, encodedMessage, configuration.Sender, unicode);

                using var request = new HttpRequestMessage(HttpMethod.Post, requestUrl);

                using var client = clientFactory.CreateClient();

                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead);

                if (!response.IsSuccessStatusCode)
                {
                    return false;
                }

                string resultCode = await response.Content.ReadAsStringAsync();

                result = resultCode == "0";
            }
            catch (Exception ex)
            {
                result = false;

                logger.LogWarning(LoggingEvents.SendSMS, ex, "Failed to send sms");
            }

            return result;
        }

        private string toUnicode(string message)
        {
            string arabicmessage = string.Empty;

            UnicodeEncoding encoding = new UnicodeEncoding();

            for (int i = 0; i < message.Length; i++)
            {
                byte[] charachterBytes = encoding.GetBytes(message.Substring(i, 1));

                string hexString = toHexaDecimal(charachterBytes[1] + charachterBytes[0].ToString("X"));

                arabicmessage += hexString;
            }

            return arabicmessage;
        }

        private string toHexaDecimal(string messg)
        {
            string temp = string.Empty;

            switch (messg.Length)
            {
                case 1: temp = "000" + messg; break;
                case 2: temp = "00" + messg; break;
                case 3: temp = "0" + messg; break;
                case 4: temp = messg; break;
            }

            return temp;
        }
    }
}
