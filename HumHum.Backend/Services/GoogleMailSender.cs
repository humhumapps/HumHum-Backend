using Google.Apis.Auth.OAuth2;
using Google.Apis.Util;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using RazorLight;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class GoogleMailSender : IEmailSender
    {
        private readonly EmailServiceCredentialsOptions config;
        private readonly ILogger<GoogleMailSender> logger;

        public GoogleMailSender(IOptions<EmailServiceCredentialsOptions> config, ILogger<GoogleMailSender> logger)
        {
            this.config = config.Value;
            this.logger = logger;
        }

        public async Task<bool> SendEmailAsync(string emailAddress, string template, EmailViewModel model)
        {
            try
            {
                var engine = new RazorLightEngineBuilder()
                    .UseEmbeddedResourcesProject(typeof(Program))
                    .UseMemoryCachingProvider()
                    .Build();

                string templatePath = string.Format("EmailTemplates.{0}", template);

                string htmlBody = await engine.CompileRenderAsync<object>(templatePath, model);

                MimeMessage message = new MimeMessage();

                message.From.Add(new MailboxAddress(config.SupportEmail, config.SupportEmail));
                message.To.Add(new MailboxAddress(emailAddress, emailAddress));

                message.Subject = model.Title;

                var bodyBuilder = new BodyBuilder();
                bodyBuilder.HtmlBody = htmlBody;

                message.Body = bodyBuilder.ToMessageBody();

                return await sendAsync(message);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SendEmail, ex, "Unable to send email");
            }

            return false;
        }

        public async Task<bool> SendEmailsAsync(string title, string body, MailAttachment[] attachments, params string[] emails)
        {
            try
            {
                MimeMessage message = new MimeMessage();

                message.From.Add(new MailboxAddress(config.SupportEmail, config.SupportEmail));

                foreach (string emailAddress in emails)
                {
                    message.To.Add(new MailboxAddress(emailAddress, emailAddress));
                }

                message.Subject = title;

                var bodyBuilder = new BodyBuilder();

                if (!string.IsNullOrWhiteSpace(body))
                {
                    bodyBuilder.TextBody = body;
                }

                if (attachments?.Length > 0)
                {
                    foreach (MailAttachment mailAttachment in attachments)
                    {
                        await bodyBuilder.Attachments.AddAsync(mailAttachment.FileName, mailAttachment.FileContent, ContentType.Parse(mailAttachment.ContentType));
                    }
                }

                message.Body = bodyBuilder.ToMessageBody();

                return await sendAsync(message);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SendEmail, ex, "Unable to send emails");
            }

            return false;
        }

        private async Task<bool> sendAsync(MimeMessage message)
        {
            ServiceAccountCredential googleCredentials = GoogleCredential
                .FromJson(config.AccessSecret)
                .CreateScoped(new[] { "https://mail.google.com/" })
                .CreateWithUser(config.SupportEmail)
                .UnderlyingCredential as ServiceAccountCredential;

            if (googleCredentials.Token == null || googleCredentials.Token.IsExpired(SystemClock.Default))
            {
                bool isRefreshed = await googleCredentials.RequestAccessTokenAsync(CancellationToken.None);

                if (!isRefreshed)
                {
                    return false;
                }
            }

            using var client = new SmtpClient();

            await client.ConnectAsync(config.ServerAddress, 465, SecureSocketOptions.SslOnConnect);

            SaslMechanismOAuth2 auth = new SaslMechanismOAuth2(config.SupportEmail, googleCredentials.Token.AccessToken);

            await client.AuthenticateAsync(auth);

            string response = await client.SendAsync(message);

            await client.DisconnectAsync(true);

            return true;
        }
    }
}
