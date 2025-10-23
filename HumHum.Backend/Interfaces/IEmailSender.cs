using HumHum.Backend.Models;
using HumHum.Backend.ViewModels;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IEmailSender
    {
        Task<bool> SendEmailAsync(string emailAddress, string template, EmailViewModel model);

        Task<bool> SendEmailsAsync(string title, string body, MailAttachment[] attachments, params string[] emails);
    }
}
