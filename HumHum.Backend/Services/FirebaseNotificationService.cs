using FirebaseAdmin.Messaging;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class FirebaseNotificationService : INotificationService
    {
        private readonly NotificationConfiguration configuration;
        private readonly ILogger<FirebaseNotificationService> logger;

        public FirebaseNotificationService(IOptions<NotificationConfiguration> configuration,
            ILogger<FirebaseNotificationService> logger)
        {
            this.configuration = configuration.Value;
            this.logger = logger;
        }

        public async Task<bool> NotifyAllAsync(string topic, NotificationPayload notification, Dictionary<string, string> data,
            int? timeToLive = null)
        {
            Aps aps;

            if (notification != null)
            {
                data[Notifications.Title] = notification.Title;
                data[Notifications.Body] = notification.Body;

                aps = new Aps()
                {
                    Alert = new ApsAlert()
                    {
                        Title = notification.Title,
                        Body = notification.Body
                    },
                    Sound = notification.Sound,
                    ContentAvailable = data != null
                };
            }
            else
            {
                aps = new Aps()
                {
                    ContentAvailable = data != null
                };
            }

            Message message = new Message()
            {
                Topic = topic,
                Data = data,
                Android = new AndroidConfig()
                {
                    Priority = Priority.High,
                    TimeToLive = timeToLive != null ? TimeSpan.FromSeconds(timeToLive.Value) : null
                },
                Apns = new ApnsConfig()
                {
                    Aps = aps,
                    CustomData = data?.ToDictionary(pair => pair.Key, pair => (object)pair.Value)
                }
            };

            return await SendNotificationAsync(message);
        }

        public async Task<bool> NotifyAllCaptainsAsync(string topic, NotificationPayload notification, Dictionary<string, string> data, int? timeToLive = null)
        {
            Aps aps;

            if (notification != null)
            {
                data[Notifications.Title] = notification.Title;
                data[Notifications.Body] = notification.Body;

                aps = new Aps()
                {
                    Alert = new ApsAlert()
                    {
                        Title = notification.Title,
                        Body = notification.Body
                    },
                    Sound = notification.Sound,
                    ContentAvailable = data != null
                };
            }
            else
            {
                aps = new Aps()
                {
                    ContentAvailable = data != null
                };
            }

            Message message = new Message()
            {
                Topic = topic,
                Data = data,
                Android = new AndroidConfig()
                {
                    Priority = Priority.High,
                    TimeToLive = timeToLive != null ? TimeSpan.FromSeconds(timeToLive.Value) : null,
                    //RestrictedPackageName = configuration.CaptainsAppPackageName
                },
                Apns = new ApnsConfig()
                {
                    Aps = aps,
                    CustomData = data?.ToDictionary(pair => pair.Key, pair => (object)pair.Value)
                }
            };

            return await SendNotificationAsync(message);
        }

        public async Task<bool> NotifyAllClientsAsync(string topic, NotificationPayload notification, Dictionary<string, string> data, int? timeToLive = null)
        {
            Aps aps;

            if (notification != null)
            {
                data[Notifications.Title] = notification.Title;
                data[Notifications.Body] = notification.Body;

                aps = new Aps()
                {
                    Alert = new ApsAlert()
                    {
                        Title = notification.Title,
                        Body = notification.Body
                    },
                    Sound = notification.Sound,
                    ContentAvailable = data != null
                };
            }
            else
            {
                aps = new Aps()
                {
                    ContentAvailable = data != null
                };
            }

            Message message = new Message()
            {
                Topic = topic,
                Data = data,
                Android = new AndroidConfig()
                {
                    Priority = Priority.High,
                    TimeToLive = timeToLive != null ? TimeSpan.FromSeconds(timeToLive.Value) : null,
                    //RestrictedPackageName = configuration.ClientsAppPackageName
                },
                Apns = new ApnsConfig()
                {
                    Aps = aps,
                    CustomData = data?.ToDictionary(pair => pair.Key, pair => (object)pair.Value)
                }
            };

            return await SendNotificationAsync(message);
        }

        public async Task<bool> NotifyCaptainAsync(NotificationPayload notification, Dictionary<string, string> data, string token, string category = null, int? timeToLive = null)
        {
            Aps aps;

            if (notification != null)
            {
                data[Notifications.Title] = notification.Title;
                data[Notifications.Body] = notification.Body;

                aps = new Aps()
                {
                    Alert = new ApsAlert()
                    {
                        Title = notification.Title,
                        Body = notification.Body
                    },
                    Sound = notification.Sound,
                    ContentAvailable = data != null,
                    Category = category
                };
            }
            else
            {
                aps = new Aps()
                {
                    ContentAvailable = data != null,
                    Category = category
                };
            }

            Message message = new Message()
            {
                Token = token,
                Data = data,
                Android = new AndroidConfig()
                {
                    Priority = Priority.High,
                    TimeToLive = timeToLive != null ? TimeSpan.FromSeconds(timeToLive.Value) : null,
                    //RestrictedPackageName = configuration.CaptainsAppPackageName
                },
                Apns = new ApnsConfig()
                {
                    Aps = aps,
                    CustomData = data?.ToDictionary(pair => pair.Key, pair => (object)pair.Value)
                }
            };

            return await SendNotificationAsync(message);
        }

        public async Task<bool> NotifyCaptainsAsync(NotificationPayload notification, Dictionary<string, string> data, List<string> tokens, string category = null, int? timeToLive = null)
        {
            List<bool> results = new List<bool>();

            if (tokens.Count > 500)
            {
                foreach (List<string> captainsGroup in tokens.SplitList(500))
                {
                    bool result = await SendAllNotificationsAsync(configuration.CaptainsAppPackageName, notification, data, captainsGroup, category, timeToLive);

                    results.Add(result);
                }
            }
            else
            {
                bool result = await SendAllNotificationsAsync(configuration.CaptainsAppPackageName, notification, data, tokens, category, timeToLive);

                results.Add(result);
            }

            return results.All(r => r);
        }

        public async Task<bool> NotifyClientAsync(NotificationPayload notification, Dictionary<string, string> data, string token, int? timeToLive = null)
        {
            Aps aps;

            if (notification != null)
            {
                data[Notifications.Title] = notification.Title;
                data[Notifications.Body] = notification.Body;

                aps = new Aps()
                {
                    Alert = new ApsAlert()
                    {
                        Title = notification.Title,
                        Body = notification.Body
                    },
                    Sound = notification.Sound,
                    ContentAvailable = data != null
                };
            }
            else
            {
                aps = new Aps()
                {
                    ContentAvailable = data != null
                };
            }

            Message message = new Message()
            {
                Token = token,
                Data = data,
                Android = new AndroidConfig()
                {
                    Priority = Priority.High,
                    TimeToLive = timeToLive != null ? TimeSpan.FromSeconds(timeToLive.Value) : null,
                    //RestrictedPackageName = configuration.ClientsAppPackageName
                },
                Apns = new ApnsConfig()
                {
                    Aps = aps,
                    CustomData = data?.ToDictionary(pair => pair.Key, pair => (object)pair.Value),
                },
            };

            return await SendNotificationAsync(message);

            /*            PushNotification pushNotification = new PushNotification()
                        {
                            To = token,
                            Priority = Notifications.HighPriority,
                            TimeToLive = timeToLive,
                            //RestrictedPackageName = Notifications.ClientsAppPackageName,
                            Notification = notification,
                            Data = data
                        };

                        return await notifyAsync(configuration.AppServerKey, pushNotification);*/
        }

        public async Task<bool> NotifyClientsAsync(NotificationPayload notification, Dictionary<string, string> data, List<string> tokens, int? timeToLive = null)
        {
            List<bool> results = new List<bool>();

            if (tokens.Count > 500)
            {
                foreach (List<string> captainsGroup in tokens.SplitList(500))
                {
                    bool result = await SendAllNotificationsAsync(configuration.ClientsAppPackageName, notification, data, captainsGroup, null, timeToLive);

                    results.Add(result);
                }
            }
            else
            {
                bool result = await SendAllNotificationsAsync(configuration.ClientsAppPackageName, notification, data, tokens, null, timeToLive);

                results.Add(result);
            }

            return results.All(r => r);
        }

        public async Task<bool> NotifyEmployeeAsync(NotificationPayload notification, Dictionary<string, string> data, string token, int? timeToLive = null)
        {
            Aps aps;

            if (notification != null)
            {
                data[Notifications.Title] = notification.Title;
                data[Notifications.Body] = notification.Body;

                aps = new Aps()
                {
                    Alert = new ApsAlert()
                    {
                        Title = notification.Title,
                        Body = notification.Body
                    },
                    Sound = notification.Sound,
                    ContentAvailable = data != null
                };
            }
            else
            {
                aps = new Aps()
                {
                    ContentAvailable = data != null
                };
            }

            Message message = new Message()
            {
                Token = token,
                Data = data,
                Android = new AndroidConfig()
                {
                    Priority = Priority.High,
                    TimeToLive = timeToLive != null ? TimeSpan.FromSeconds(timeToLive.Value) : null,
                    //RestrictedPackageName = configuration.PartnersAppPackageName
                },
                Apns = new ApnsConfig()
                {
                    Aps = aps,
                    CustomData = data?.ToDictionary(pair => pair.Key, pair => (object)pair.Value)
                }
            };

            return await SendNotificationAsync(message);
        }

        public async Task<bool> NotifyAdminsAsync(NotificationPayload notification, Dictionary<string, string> data, List<string> tokens, int? timeToLive = null)
        {
            List<bool> results = new List<bool>();

            if (tokens.Count > 500)
            {
                foreach (List<string> captainsGroup in tokens.SplitList(500))
                {
                    bool result = await SendAllNotificationsAsync(null, notification, data, captainsGroup, null, timeToLive);

                    results.Add(result);
                }
            }
            else
            {
                bool result = await SendAllNotificationsAsync(null, notification, data, tokens, null, timeToLive);

                results.Add(result);
            }

            return results.All(r => r);
        }

        private async Task<bool> SendAllNotificationsAsync(string packageName, NotificationPayload notification, Dictionary<string, string> data, List<string> tokens, string category = null, int? timeToLive = null)
        {
            try
            {
                if (!tokens.Any())
                {
                    return true;
                }

                AndroidConfig androidConfig = new AndroidConfig()
                {
                    Priority = Priority.High,
                    TimeToLive = timeToLive != null ? TimeSpan.FromSeconds(timeToLive.Value) : null,
                    //RestrictedPackageName = packageName
                };

                IDictionary<string, object> customData = data?.ToDictionary(pair => pair.Key, pair => (object)pair.Value);

                Aps aps;

                if (notification != null)
                {
                    data[Notifications.Title] = notification.Title;
                    data[Notifications.Body] = notification.Body;

                    aps = new Aps()
                    {
                        Alert = new ApsAlert()
                        {
                            Title = notification.Title,
                            Body = notification.Body
                        },
                        Sound = notification.Sound,
                        ContentAvailable = data != null,
                        Category = category
                    };
                }
                else
                {
                    aps = new Aps()
                    {
                        ContentAvailable = data != null,
                        Category = category
                    };
                }

                List<Message> messages = tokens.Select(token => new Message()
                {
                    Token = token,
                    Data = data,
                    Android = androidConfig,
                    Apns = new ApnsConfig()
                    {
                        Aps = aps,
                        CustomData = customData
                    }
                }).ToList();

                BatchResponse response = await FirebaseMessaging.DefaultInstance.SendEachAsync(messages);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(eventId: LoggingEvents.SendNotification, ex, "Failed to send notifications!");

                return false;
            }
        }

        private async Task<bool> SendNotificationAsync(Message message)
        {
            try
            {
                string response = await FirebaseMessaging.DefaultInstance.SendAsync(message);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(eventId: LoggingEvents.SendNotification, ex, "Failed to send notification!");

                return false;
            }
        }
    }
}
