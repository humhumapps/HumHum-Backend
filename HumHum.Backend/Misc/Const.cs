using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using System;
using X.PagedList.Web.Common;

namespace HumHum.Backend.Misc
{
    public static class Const
    {
        public static JsonSerializerSettings SerializerSettings;

        public static PagedListRenderOptions PaginationRenderOptions = new PagedListRenderOptions()
        {
            DisplayEllipsesWhenNotShowingAllPageNumbers = true,
            DisplayItemSliceAndTotal = true,
            DisplayLinkToFirstPage = PagedListDisplayMode.Always,
            DisplayLinkToIndividualPages = true,
            DisplayLinkToNextPage = PagedListDisplayMode.Always,
            DisplayLinkToLastPage = PagedListDisplayMode.Always,
            DisplayLinkToPreviousPage = PagedListDisplayMode.Always,
            DisplayPageCountAndCurrentLocation = false,
        };

        static Const()
        {
            SerializerSettings = new JsonSerializerSettings();
            SerializerSettings.ContractResolver = new DefaultContractResolver();
            SerializerSettings.Converters.Add(new IsoDateTimeConverter());
            SerializerSettings.Converters.Add(new ObjectIdConverter());
            SerializerSettings.Converters.Add(new GeoJsonPointConverter());
            SerializerSettings.Converters.Add(new GeoJsonPolygonConverter());
            SerializerSettings.NullValueHandling = NullValueHandling.Ignore;
            SerializerSettings.MissingMemberHandling = MissingMemberHandling.Ignore;
        }

        public static class Application
        {
            public const string EnglishLanguage = "en";
            public const string ArabicLanguage = "ar";

            public const string Name = "humhum_backend";
            public const string DataProtectionDataKey = "humhum_backend_app_data";
            public const string RedisCacheName = "humhum_backend_redis_instance";
            public const string RedisJobPrefix = "humhum_backend_redis_jobs";
            public const string CaptainsAccountsJobId = "captains_accounts_job";
            public const string CaptainsAvailabilityJobId = "captains_availability_job";
            public const string BranchesProductsAvailabilityJobId = "branches_products_availability_job";
            public const string RedisChatAppPrefix = "humhum_chat_redis";
            public const string SessionCookieName = "humhum_backend_session_cookie";
            public const string LanguageCookieName = "HumHum.Language";
            public const string AppLanguageHeader = "X-App-Language";
            public const string UidHeader = "X-Uid";

            public const int DefaultApiPageSize = 20;

            public const string LocalTimeZoneIdentifier = "Asia/Riyadh";
            public static string ScriptsVersion = DateTime.Now.Ticks.ToString();

            public static string[] ExcludedMobileNumbers = new string[]
            {
                "+966588888888",
                "+966577777777",
                //"+966572222222"
            };
        }

        public static class Formats
        {
            public const string DateTime = "d-M-yyyy H:mm:ss zzz";
            public const string Date = "d-M-yyyy";
            public const string Time = "h:mm tt";
            public const string Html5Date = "yyyy-MM-dd";
            public const string Html5DateTime = "yyyy-MM-dd HH:mm:ss";
            public const string DisplayDateTime = "yyyy/MM/dd HH:mm";
            public const string DisplayDate = "yyyy/MM/dd";
            public const string InternationalPhoneNumberPattern = "^(\\+[0-9]{2,}[0-9]{4,}[0-9]*)(x?[0-9]{1,})?$";

            public const string ExcelSheetMimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            public const string ZipMimeType = "application/zip";
        }

        public static class Global
        {
            public const string AdminsScheme = "admins_scheme";
            public const string AdminPolicy = "admin_policy";
            public const string AdminRole = "admin_role";

            public const string ManagersScheme = "managers_scheme";
            public const string ManagerPolicy = "manager_policy";
            public const string ManagerRole = "manager_role";

            public const string PartnersEmployeesScheme = "partners_employees_scheme";
            public const string PartnerEmployeePolicy = "partner_employee_policy";
            public const string PartnerEmployeeRole = "partner_employee_role";

            public const string CaptainsScheme = "captains_scheme";
            public const string CaptainPolicy = "captain_policy";
            public const string CaptainRole = "captain_role";

            public const string ClientsScheme = "clients_scheme";
            public const string ClientPolicy = "client_policy";
            public const string ClientRole = "client_role";

            /*            public const string OperatorsScheme = "operators_scheme";
                        public const string OperatorPolicy = "operator_policy";
                        public const string OperatorRole = "operator_role";*/

            public const string ApiKeysScheme = "api_keys_scheme";
            public const string ApiKeysPolicy = "api_keys_policy";
            public const string GrubtechApiKeyRole = "grubtech_api_key_role";
            public const string EssalyApiKeyRole = "essaly_api_key_role";

            public const string Uid = "uid";
            public const string ForgotPasswordKey = "forgot_password_%s";
        }

        public static class Parameters
        {
            public const string Id = "Id";
            public const string PhotoUrl = "PhotoUrl";

            public const string SessionToken = "SessionToken";
            public const string Model = "Model";
            public const string ProfilePhoto = "ProfilePhoto";
            public const string CheckoutUrl = "CheckoutUrl";
            public const string FinalizePaymentUrl = "FinalizePaymentUrl";
            public const string WalletBalance = "WalletBalance";
            public const string StoreProducts = "StoreProducts";
            public const string SavedAddress = "SavedAddress";
            public const string OrderId = "OrderId";
            public const string SendTime = "SendTime";
            public const string ExceededWalletLimit = "ExceededWalletLimit";
            public const string Availability = "availability";
        }

        public static class Notifications
        {
            public const string AllUsersArabicTopic = "all_users_ar";
            public const string AllCaptainsArabicTopic = "all_captains_ar";
            public const string AllClientsArabicTopic = "all_clients_ar";
            public const string AllOperatorsArabicTopic = "all_operators_ar";

            public const string AllUsersEnglishTopic = "all_users_en";
            public const string AllCaptainsEnglishTopic = "all_captains_en";
            public const string AllClientsEnglishTopic = "all_clients_en";
            public const string AllOperatorsEnglishTopic = "all_operators_en";

            public const string To = "to";
            public const string RegistrationIds = "registration_ids";
            public const string CollapseKey = "collapse_key";
            public const string Priority = "priority";
            public const string TimeToLive = "time_to_live";
            public const string RestrictedPackageName = "restricted_package_name";
            public const string SoundFileName = "notification.wav";
            public const string NewOrdersSoundFileName = "orders_notification.wav";

            public const string Title = "Title";
            public const string Body = "Body";
            public const string Event = "Event";
            public const string Data = "Data";
            public const string Link = "Link";
            public const string Uid = "Uid";

            public const string HighPriority = "high";
            public const string NormalPriority = "normal";

            public const string NotifyAllEvent = "notify_all_event";
            public const string NotifyAllCaptainsEvent = "notify_all_captains_event";
            public const string NotifyAllClientsEvent = "notify_all_clients_event";
            public const string NotifyCaptainsEvent = "notify_captains_event";
            public const string NotifyClientsEvent = "notify_clients_event";

            //Clients only events
            public const string NoCaptainsFoundEvent = "no_captains_found_event";
            public const string CaptainAcceptedOrderEvent = "captain_accepted_order_event";
            public const string CaptainPickedUpOrderEvent = "captain_picked_up_order_event";
            public const string CaptainFinishedOrderEvent = "captain_finished_order_event";
            public const string OrderWasRefundedSuccessfully = "order_was_refunded_successfully";
            public const string ClientCaptainLocationUpdated = "client_captain_location_updated";
            public const string ClientNewOrderChatMessageEvent = "client_new_order_chat_message_event";
            public const string ClientNewSupportTicketEvent = "client_new_support_ticket_event";
            public const string ClientNewSupportChatMessageEvent = "client_new_support_chat_message_event";
            public const string ClientSupportTicketWasClosed = "client_support_ticket_was_closed";

            //Captains only events
            public const string NewOrderEvent = "new_order_event";
            public const string CaptainNewOrderChatMessageEvent = "captain_new_order_chat_message_event";
            public const string ClientPaidForTheOrderEvent = "client_paid_for_the_order_event";
            public const string CaptainAccountStatusChanged = "captain_account_status_changed";
            public const string TransferredOrderToCaptain = "transferred_order_to_captain";
            public const string ChangedOrderCaptain = "changed_order_captain";
            public const string CaptainSTCPayPayoutFailed = "captain_stc_payout_failed";
            public const string CaptainNewSupportTicketEvent = "captain_new_support_ticket_event";
            public const string CaptainNewSupportChatMessageEvent = "captain_new_support_chat_message_event";
            public const string CaptainSupportTicketWasClosed = "captain_support_ticket_was_closed";
            public const string CaptainAvailabilityWasChanged = "captain_availability_was_changed";

            //Clients and captains events
            public const string ClientCancelledOrderEvent = "client_cancelled_order_event";
            public const string CaptainCancelledOrderEvent = "captain_cancelled_order_event";
            public const string AddedBalanceToWallet = "added_balance_to_wallet";
            public const string DeductedBalanceFromWallet = "deducted_balance_from_wallet";
            public const string EmployeeNewSupportChatMessageEvent = "employee_new_support_chat_message_event";
        }
    }
}
