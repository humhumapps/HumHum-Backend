using HumHum.Backend.Attributes;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Shared;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("AdminsNotifications")]
    public class AdminNotification : DatabaseDocument
    {
        public UserInfo AdminInfo { get; set; }

        public string ArabicTitle { get; set; }

        public string EnglishTitle { get; set; }

        public string ArabicMessage { get; set; }

        public string EnglishMessage { get; set; }

        public string ArabicHtmlContent { get; set; }

        public string EnglishHtmlContent { get; set; }

        public string Link { get; set; }

        public Dictionary<string, string> Data { get; set; }

        public DateTime ExpirationDate { get; set; }

        public DateTime Time { get; set; }

        public NotificationType NotificationType { get; set; }

        public List<string> TargetedCaptains { get; set; }

        public List<string> TargetedClients { get; set; }

        public AdminNotification()
        {

        }

        public AdminNotification(UserInfo adminInfo, NotificationType notificationType, AppNotification appNotification,
            List<string> targetedCaptains, List<string> targetedClients)
        {
            AdminInfo = adminInfo;
            ArabicTitle = appNotification.ArabicTitle;
            EnglishTitle = appNotification.EnglishTitle;
            ArabicMessage = appNotification.ArabicMessage;
            EnglishMessage = appNotification.EnglishMessage;
            ArabicHtmlContent = appNotification.ArabicHtmlContent;
            EnglishHtmlContent = appNotification.EnglishHtmlContent;
            Link = appNotification.Link;
            Data = appNotification.Data;
            ExpirationDate = appNotification.ExpirationDate.Value;
            Time = appNotification.Time;
            NotificationType = notificationType;
            TargetedCaptains = targetedCaptains;
            TargetedClients = targetedClients;
        }
    }
}
