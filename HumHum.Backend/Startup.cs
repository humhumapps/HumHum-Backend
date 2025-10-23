using Asp.Versioning;
using Asp.Versioning.ApplicationModels;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Hangfire;
using Hangfire.Redis;
using HumHum.Backend.Areas.Admins;
using HumHum.Backend.Areas.Captains;
using HumHum.Backend.Areas.Clients;
using HumHum.Backend.Areas.Partners;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.Services;
using IbanNet.DependencyInjection.ServiceProvider;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using StackExchange.Redis;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using X.PagedList.Web.Common;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend
{
    public class Startup
    {
        public static ConnectionMultiplexer Redis;

        public IConfiguration Configuration { get; }

        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            services.Configure<ServerConfiguration>(Configuration.GetSection("ServerConfiguration"));

            Redis = ConnectionMultiplexer.Connect(Configuration["REDIS_URL"]);

            services.AddDataProtection()
                .PersistKeysToStackExchangeRedis(Redis, Application.DataProtectionDataKey)
                .SetApplicationName(Application.Name);

            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = Configuration["REDIS_URL"];
                options.InstanceName = Application.RedisCacheName;
            });

            bool isDevelopment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development";

            services.AddSession(options =>
            {
                options.Cookie.Name = Application.SessionCookieName;
                //options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SecurePolicy = isDevelopment ? CookieSecurePolicy.None : CookieSecurePolicy.Always;
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.IdleTimeout = TimeSpan.FromMinutes(30);
            });

            services.Configure<NotificationConfiguration>(Options =>
            {
                Options.CaptainsAppPackageName = Configuration.GetSection("Notification:CaptainsAppPackageName").Value;
                Options.ClientsAppPackageName = Configuration.GetSection("Notification:ClientsAppPackageName").Value;
                Options.PartnersAppPackageName = Configuration.GetSection("Notification:PartnersAppPackageName").Value;
            });

            services.Configure<STCPayoutPaymentConfiguration>(Options =>
            {
                Options.STCPayoutUrl = Configuration.GetSection("STCPayoutPayment:STCPayoutUrl").Value;
                Options.ClientCertificatePassphrase = Configuration.GetSection("STCPayoutPayment:ClientCertificatePassphrase").Value;
                Options.ClientMID = Configuration.GetSection("STCPayoutPayment:ClientMID").Value;
            });

            services.Configure<CITCConfig>(Options =>
            {
                Options.ApiUrl = Configuration.GetSection("CITC:ApiUrl").Value;
                Options.CompanyName = Configuration.GetSection("CITC:CompanyName").Value;
                Options.Password = Configuration.GetSection("CITC:Password").Value;
            });

            services.Configure<TransportGeneralAuthorityConfig>(Options =>
            {
                Options.ApiUrl = Configuration.GetSection("TransportGeneralAuthority:ApiUrl").Value;
                Options.AppId = Configuration.GetSection("TransportGeneralAuthority:AppId").Value;
                Options.AppKey = Configuration.GetSection("TransportGeneralAuthority:AppKey").Value;
                Options.ClientId = Configuration.GetSection("TransportGeneralAuthority:ClientId").Value;
            });

            if (isDevelopment)
            {
                services.AddCors(options =>
                {
                    options.AddPolicy(name: "AllowLocalDevelopmentCors", policy =>
                    {
                        policy.WithOrigins("https://localhost:8080", "http://localhost:8080", "https://127.0.0.1:8080", "http://127.0.0.1:8080");
                        policy.AllowCredentials();
                        policy.AllowAnyMethod();
                        policy.AllowAnyHeader();

                        policy.Build();
                    });
                });
            }

            services.AddHttpClient();

            services.AddHttpClient<STCPayPayoutService>().ConfigurePrimaryHttpMessageHandler(() =>
            {
                string clientCertificate = Configuration["STCPayClientCertificate"];

                string clientCertificatePassphrase = Configuration.GetSection("STCPayoutPayment:ClientCertificatePassphrase").Value;

                byte[] certificateData = Convert.FromBase64String(clientCertificate);

                var handler = new HttpClientHandler();

                X509Certificate2 finalCertificate;

                if (isDevelopment)
                {
                    X509Certificate2 originalCertificate = new X509Certificate2(certificateData, clientCertificatePassphrase, (X509KeyStorageFlags)36);

                    finalCertificate = new X509Certificate2(originalCertificate.Export(X509ContentType.Pkcs12));
                }
                else
                {
                    finalCertificate = new X509Certificate2(certificateData, clientCertificatePassphrase, X509KeyStorageFlags.DefaultKeySet);
                }

                handler.ClientCertificates.Add(finalCertificate);

                return handler;
            });

            services.AddHttpClient<TransportGeneralAuthorityService>().ConfigureHttpClient(c =>
            {

            });

            services.AddHttpClient<GrubtechApiService>().ConfigureHttpClient(c =>
            {
                c.DefaultRequestHeaders.TryAddWithoutValidation("X-API-KEY", Configuration.GetSection("Grubtech:ApiKey").Value);
            })
            .SetHandlerLifetime(TimeSpan.FromMinutes(5))
            .AddPolicyHandler(GrubtechUtilities.GetApiRetryPolicy());

            services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();

            services.Configure<CookiePolicyOptions>(options =>
            {
                options.CheckConsentNeeded = context => true;
                //options.MinimumSameSitePolicy = SameSiteMode.Strict;
                options.MinimumSameSitePolicy = isDevelopment ? SameSiteMode.None : SameSiteMode.Strict;
            });

            services.AddHangfire(configuration =>
            {
                configuration.UseSerializerSettings(SerializerSettings);
                configuration.UseRedisStorage(Redis, new RedisStorageOptions() { Prefix = Application.RedisJobPrefix });
            });

            services.AddHangfireServer(options => options.SchedulePollingInterval = TimeSpan.FromSeconds(5));

            services.AddLocalization();

            services.AddTransient<IApiControllerFilter, NoControllerFilter>();

            services.AddApiVersioning(options =>
            {
                options.AssumeDefaultVersionWhenUnspecified = true;
                options.ApiVersionReader = new HeaderApiVersionReader("X-Api-Version");
            }).AddMvc();

            services.AddMvc(setupAction: o =>
            {
                o.EnableEndpointRouting = false;
                o.ModelBinderProviders.RemoveType<DateTimeModelBinderProvider>();
                o.ModelBinderProviders.Insert(0, new InvariantDecimalModelBinderProvider());
            })
                .AddRazorRuntimeCompilation()
                .AddNewtonsoftJson(options =>
                {
                    options.SerializerSettings.ContractResolver = new DefaultContractResolver();
                    options.SerializerSettings.Converters.Add(new IsoDateTimeConverter());
                    options.SerializerSettings.Converters.Add(new ObjectIdConverter());
                    options.SerializerSettings.Converters.Add(new GeoJsonPointConverter());
                    options.SerializerSettings.Converters.Add(new GeoJsonPolygonConverter());
                    options.SerializerSettings.NullValueHandling = NullValueHandling.Ignore;
                    options.SerializerSettings.MissingMemberHandling = MissingMemberHandling.Ignore;
                })
                .AddRazorPagesOptions(options =>
                {
                    options.Conventions.AuthorizeAreaFolder("Admins", "/", Global.AdminPolicy);
                    options.Conventions.AuthorizeAreaFolder("Managers", "/", Global.ManagerPolicy);
                    options.Conventions.AuthorizeAreaFolder("Grubtech", "/", Global.ApiKeysPolicy);
                    options.Conventions.AuthorizeAreaFolder("Essaly", "/", Global.ApiKeysPolicy);
                    options.Conventions.AuthorizeAreaFolder("Partners", "/", Global.PartnerEmployeePolicy);
                    options.Conventions.AuthorizeAreaFolder("Operators", "/", Global.AdminPolicy);
                    options.Conventions.AuthorizeAreaFolder("CaptainsManagement", "/", Global.ManagerPolicy);

                    options.Conventions.AllowAnonymousToAreaFolder("Website", "/");

                    options.Conventions.AllowAnonymousToAreaPage("Admins", "/Account/Login");
                    options.Conventions.AllowAnonymousToAreaPage("Admins", "/Account/Logout");
                    options.Conventions.AllowAnonymousToAreaPage("Admins", "/Account/ForgotPassword");
                    options.Conventions.AllowAnonymousToAreaPage("Admins", "/Account/ResetPassword");
                    options.Conventions.AddAreaPageRoute("Admins", "/Account/Login", "/Admins/Login");

                    options.Conventions.AllowAnonymousToAreaPage("Managers", "/Account/Login");
                    options.Conventions.AllowAnonymousToAreaPage("Managers", "/Account/Logout");
                    options.Conventions.AllowAnonymousToAreaPage("Managers", "/Account/ForgotPassword");
                    options.Conventions.AllowAnonymousToAreaPage("Managers", "/Account/ResetPassword");
                    options.Conventions.AddAreaPageRoute("Managers", "/Account/Login", "/Managers/Login");

                    options.Conventions.AddAreaPageRoute("Website", "/Message", "/Message");
                    options.Conventions.AddAreaPageRoute("Website", "/SetLanguage", "/SetLanguage");
                    options.Conventions.AddAreaPageRoute("Website", "/FinishedPayment", "/FinishedPayment");
                    options.Conventions.AddAreaPageRoute("Website", "/Index", "/Index");
                    options.Conventions.AddAreaPageRoute("Website", "/Index", "/");
                    options.Conventions.AddAreaPageRoute("Website", "/Download", "/Download");

                    options.Conventions.AddAreaPageRoute("Website", "/Captains/FinalizePayment", "/Captains/FinalizePayment");
                    options.Conventions.AddAreaPageRoute("Website", "/Captains/Register", "/Captains/Register");
                    options.Conventions.AddAreaPageRoute("Website", "/Terms", "/Terms");
                    options.Conventions.AddAreaPageRoute("Website", "/PrivacyPolicy", "/PrivacyPolicy");

                    options.Conventions.AddAreaPageRoute("Website", "/Clients/ConfirmOrder", "/Clients/ConfirmOrder");
                    options.Conventions.AddAreaPageRoute("Website", "/Clients/FinalizePayment", "/Clients/FinalizePayment");
                })
                .AddViewLocalization(LanguageViewLocationExpanderFormat.Suffix, o => o.ResourcesPath = "Resources")
                .AddDataAnnotationsLocalization(o =>
                {
                    o.DataAnnotationLocalizerProvider = (t, f) => f.Create("SharedResource", "HumHum.Backend");
                });

            /*            services.AddSpaStaticFiles(options =>
                        {
                            options.RootPath = "wwwroot/Operations";
                        });*/

            /*            services.AddSpaStaticFiles(options =>
                        {
                            options.RootPath = "wwwroot/Management";
                        });*/

            services.AddSignalR()
            .AddHubOptions<CaptainsChatHub>(o => o.AddFilter<HubAccountFilter>())
            .AddHubOptions<CaptainsSupportChatHub>(o => o.AddFilter<HubAccountFilter>())
            .AddHubOptions<ClientsChatHub>(o => o.AddFilter<HubAccountFilter>())
            .AddHubOptions<ClientsSupportChatHub>(o => o.AddFilter<HubAccountFilter>())
            .AddHubOptions<PartnersEmployeesSupportChatHub>(o => o.AddFilter<HubAccountFilter>())
            .AddNewtonsoftJsonProtocol(options => options.PayloadSerializerSettings = SerializerSettings)
            .AddStackExchangeRedis(Configuration["REDIS_URL"],
                o => o.Configuration.ChannelPrefix = Application.RedisChatAppPrefix);

            services.Configure<RequestLocalizationOptions>(options =>
            {
                var supportedCultures = new[] { new CultureInfo(Application.ArabicLanguage), new CultureInfo(Application.EnglishLanguage) };

                options.DefaultRequestCulture = new RequestCulture(culture: Application.ArabicLanguage, uiCulture: Application.ArabicLanguage);
                options.SupportedCultures = supportedCultures;
                options.SupportedUICultures = supportedCultures;

                CookieRequestCultureProvider cookieProvider = options.RequestCultureProviders
                .First(c => c.GetType() == typeof(CookieRequestCultureProvider)) as CookieRequestCultureProvider;

                cookieProvider.Options.DefaultRequestCulture = new RequestCulture(Application.ArabicLanguage);
                cookieProvider.CookieName = Application.LanguageCookieName;

                QueryStringRequestCultureProvider queryProvider = new QueryStringRequestCultureProvider();

                CustomRequestCultureProvider customProvider = new CustomRequestCultureProvider(context =>
                {
                    if (context.Request.Headers.ContainsKey(Application.AppLanguageHeader))
                    {
                        string languageHeader = context.Request.Headers[Application.AppLanguageHeader];

                        return Task.FromResult(new ProviderCultureResult(languageHeader, languageHeader));
                    }

                    if (context.Request.Query.ContainsKey("culture"))
                    {
                        string culture = context.Request.Query["culture"];

                        return Task.FromResult(new ProviderCultureResult(culture, culture));
                    }

                    return cookieProvider.DetermineProviderCultureResult(context);
                });

                options.RequestCultureProviders.Clear();

                options.RequestCultureProviders.Insert(0, customProvider);
                options.RequestCultureProviders.Insert(1, cookieProvider);
                options.RequestCultureProviders.Insert(2, queryProvider);
            });

            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardLimit = 2;

                options.ForwardedHeaders = ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
            });

            services.AddAuthorization(configure: options =>
            {
                options.AddPolicy(Global.AdminPolicy, policyOptions =>
                {
                    policyOptions.AddAuthenticationSchemes(Global.AdminsScheme);
                    policyOptions.RequireAuthenticatedUser();
                });

                options.AddPolicy(Global.ManagerPolicy, policyOptions =>
                {
                    policyOptions.AddAuthenticationSchemes(Global.ManagersScheme);
                    policyOptions.RequireAuthenticatedUser();
                });

                options.AddPolicy(Global.PartnerEmployeePolicy, policyOptions =>
                {
                    policyOptions.AddAuthenticationSchemes(Global.PartnersEmployeesScheme);
                    policyOptions.RequireAuthenticatedUser();
                });

                options.AddPolicy(Global.CaptainPolicy, policyOptions =>
                {
                    policyOptions.AddAuthenticationSchemes(Global.CaptainsScheme);
                    policyOptions.RequireAuthenticatedUser();
                });

                options.AddPolicy(Global.ClientPolicy, policyOptions =>
                {
                    policyOptions.AddAuthenticationSchemes(Global.ClientsScheme);
                    policyOptions.RequireAuthenticatedUser();
                });

                /*                options.AddPolicy(Global.OperatorPolicy, policyOptions =>
                                {
                                    policyOptions.AddAuthenticationSchemes(Global.OperatorsScheme);
                                    policyOptions.RequireAuthenticatedUser();
                                });*/

                options.AddPolicy(Global.ApiKeysPolicy, policyOptions =>
                {
                    policyOptions.AddAuthenticationSchemes(Global.ApiKeysScheme);
                    policyOptions.RequireAuthenticatedUser();
                });
            });

            services.Configure<RedisConfiguration>(Options =>
            {
                Options.Redis = Redis;
            });

            services.Configure<MongoConnectionSettings>(Options =>
            {
                Options.Database = Configuration["DATABASE_NAME"];
                Options.Url = Configuration["MONGO_URL"];
            });

            services.Configure<StorageConfiguration>(Options =>
            {
                var storageSection = Configuration.GetSection("Storage");

                Options.ServiceEndPoint = storageSection["ServiceEndPoint"];
                Options.FormattedFileUrl = storageSection["FormattedFileUrl"];
                Options.AccountKey = storageSection["STORAGE_ACCESS_KEY"];
                Options.AccountSecret = storageSection["STORAGE_SECRET_KEY"];

                Options.AdminsContainer = storageSection["AdminsContainer"];
                Options.EmployeesContainer = storageSection["EmployeesContainer"];
                Options.CaptainsContainer = storageSection["CaptainsContainer"];
                Options.CaptainsDocumentsContainer = storageSection["CaptainsDocumentsContainer"];
                Options.ClientsContainer = storageSection["ClientsContainer"];
                Options.StoresContainer = storageSection["StoresContainer"];
                Options.ProductsContainer = storageSection["ProductsContainer"];
                Options.MenusContainer = storageSection["MenusContainer"];
                Options.AdvertisementsContainer = storageSection["AdvertisementsContainer"];
                Options.OrdersContainer = storageSection["OrdersContainer"];
                Options.SupportChatContainer = storageSection["SupportChatContainer"];
                Options.StaticFilesContainer = storageSection["StaticFilesContainer"];
            });

            var authorizationSection = Configuration.GetSection("Authorization");

            var captainsSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(authorizationSection["CaptainsSecretKey"]));

            var clientsSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(authorizationSection["ClientsSecretKey"]));

            var partnersEmployeesSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(authorizationSection["PartnersEmployeesSecretKey"]));

            var operatorsSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(authorizationSection["OperatorsSecretKey"]));

            services.Configure<JwtIssuerOptions>(options =>
            {
                options.CaptainsIssuer = authorizationSection["CaptainsIssuer"];
                options.CaptainsAudience = authorizationSection["CaptainsAudience"];
                options.CaptainsSigningCredentials = new SigningCredentials(captainsSigningKey, SecurityAlgorithms.HmacSha256);

                options.ClientsIssuer = authorizationSection["ClientsIssuer"];
                options.ClientsAudience = authorizationSection["ClientsAudience"];
                options.ClientsSigningCredentials = new SigningCredentials(clientsSigningKey, SecurityAlgorithms.HmacSha256);

                options.PartnersEmployeesIssuer = authorizationSection["PartnersEmployeesIssuer"];
                options.PartnersEmployeesAudience = authorizationSection["PartnersEmployeesAudience"];
                options.PartnersEmployeesSigningCredentials = new SigningCredentials(partnersEmployeesSigningKey, SecurityAlgorithms.HmacSha256);

                options.OperatorsIssuer = authorizationSection["OperatorsIssuer"];
                options.OperatorsAudience = authorizationSection["OperatorsAudience"];
                options.OperatorsSigningCredentials = new SigningCredentials(operatorsSigningKey, SecurityAlgorithms.HmacSha256);
            });

            services.Configure<ApiKeyGenerationOptions>(options =>
            {
                options.KeyPrefix = authorizationSection["KeyPrefix"];
                options.LengthOfKey = authorizationSection.GetValue<int>("LengthOfKey");
                options.GenerateUrlSafeKeys = authorizationSection.GetValue<bool>("GenerateUrlSafeKeys");
            });

            services.AddAuthentication().AddCookie(Global.AdminsScheme, options =>
            {
                options.Cookie.HttpOnly = true;
                options.ExpireTimeSpan = TimeSpan.FromDays(14);
                options.LoginPath = "/Admins/Account/Login";
                options.LogoutPath = "/Admins/Account/Logout";
                options.AccessDeniedPath = "/Admins/Account/Login";
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            })
            .AddCookie(Global.ManagersScheme, options =>
            {
                options.Cookie.HttpOnly = true;
                options.ExpireTimeSpan = TimeSpan.FromDays(14);
                options.LoginPath = "/Managers/Login";
                options.LogoutPath = "/Managers/Logout";
                options.AccessDeniedPath = "/Managers/Login";
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            })
            .AddJwtBearer(Global.CaptainsScheme, options =>
            {
                options.RequireHttpsMetadata = true;
                options.Authority = authorizationSection["CaptainsAuthority"];
                options.TokenValidationParameters = new TokenValidationParameters()
                {
                    ValidateIssuer = true,
                    ValidateLifetime = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    RequireExpirationTime = false,
                    ValidIssuer = authorizationSection["CaptainsIssuer"],
                    ValidAudience = authorizationSection["CaptainsAudience"],
                    IssuerSigningKey = captainsSigningKey,
                    ClockSkew = TimeSpan.Zero,
                };
                options.SaveToken = true;
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];

                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken) && (path.StartsWithSegments("/Hub/CaptainsOrders") || path.StartsWithSegments("/Hub/CaptainsChat")
                            || path.StartsWithSegments("/Hub/CaptainsSupportChat")))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            }).AddJwtBearer(Global.ClientsScheme, options =>
            {
                options.RequireHttpsMetadata = true;
                options.Authority = authorizationSection["ClientsAuthority"];
                options.TokenValidationParameters = new TokenValidationParameters()
                {
                    ValidateIssuer = true,
                    ValidateLifetime = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    RequireExpirationTime = false,
                    ValidIssuer = authorizationSection["ClientsIssuer"],
                    ValidAudience = authorizationSection["ClientsAudience"],
                    IssuerSigningKey = clientsSigningKey,
                    ClockSkew = TimeSpan.Zero,
                };
                options.SaveToken = true;
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];

                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken) && (path.StartsWithSegments("/Hub/ClientsChat")
                            || path.StartsWithSegments("/Hub/ClientsSupportChat")))
                        {
                            context.Token = accessToken;
                        }
                        return Task.CompletedTask;
                    }
                };
            }).AddJwtBearer(Global.PartnersEmployeesScheme, options =>
            {
                options.RequireHttpsMetadata = true;
                options.Authority = authorizationSection["PartnersEmployeesAuthority"];
                options.TokenValidationParameters = new TokenValidationParameters()
                {
                    ValidateIssuer = true,
                    ValidateLifetime = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    RequireExpirationTime = false,
                    ValidIssuer = authorizationSection["PartnersEmployeesIssuer"],
                    ValidAudience = authorizationSection["PartnersEmployeesAudience"],
                    IssuerSigningKey = partnersEmployeesSigningKey,
                    ClockSkew = TimeSpan.Zero,
                };
                options.SaveToken = true;
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];

                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken)
                            && path.StartsWithSegments("/Hub/PartnersEmployeesSupportChat"))
                        {
                            context.Token = accessToken;
                        }
                        return Task.CompletedTask;
                    }
                };
            })
            /*            .AddJwtBearer(Global.OperatorsScheme, options =>
                        {
                            options.RequireHttpsMetadata = true;
                            options.Authority = authorizationSection["OperatorsAuthority"];
                            options.TokenValidationParameters = new TokenValidationParameters()
                            {
                                ValidateIssuer = true,
                                ValidateLifetime = true,
                                ValidateAudience = true,
                                ValidateIssuerSigningKey = true,
                                RequireExpirationTime = false,
                                ValidIssuer = authorizationSection["OperatorsIssuer"],
                                ValidAudience = authorizationSection["OperatorsAudience"],
                                IssuerSigningKey = operatorsSigningKey,
                                ClockSkew = TimeSpan.Zero,
                            };
                            options.SaveToken = true;
                        })*/
            .AddScheme<ApiKeysAuthenticationOptions, ApiKeysAuthenticationHandler>(Global.ApiKeysScheme, null);

            services.Configure<EmailServiceCredentialsOptions>(Options =>
            {
                Options.ServerAddress = Configuration.GetSection("Email:ServerAddress").Value;
                Options.SupportEmail = Configuration.GetSection("Email:SupportEmail").Value;
                Options.AccessKey = Configuration.GetSection("Email:AccessKey").Value;

                byte[] accessSecret = Convert.FromBase64String(Configuration.GetSection("Email:AccessSecret").Value);

                Options.AccessSecret = Encoding.UTF8.GetString(accessSecret);
            });

            services.Configure<SmsConfiguration>(Options =>
            {
                Options.SmsGatewayUrl = Configuration.GetSection("Sms:SmsGatewayUrl").Value;
                Options.Sender = Configuration.GetSection("Sms:Sender").Value;
                Options.Username = Configuration.GetSection("Sms:Username").Value;
                Options.Password = Configuration.GetSection("Sms:Password").Value;
            });

            services.Configure<GeoConfiguration>(Options =>
            {
                Options.GoogleMapsApiKey = Configuration.GetSection("Geo:GoogleMapsApiKey").Value;
                Options.ReverseGeoCodingUrl = Configuration.GetSection("Geo:ReverseGeoCodingUrl").Value;
                Options.GeoMatrixUrl = Configuration.GetSection("Geo:GeoMatrixUrl").Value;
                Options.GeoDirectionsUrl = Configuration.GetSection("Geo:GeoDirectionsUrl").Value;
            });

            services.Configure<GoogleReCaptchaConfiguration>(Options =>
            {
                Options.SiteKey = Configuration.GetSection("GoogleReCaptcha:SiteKey").Value;
                Options.SecretKey = Configuration.GetSection("GoogleReCaptcha:SecretKey").Value;
            });

            services.Configure<UrwayPaymentConfig>(Options =>
            {
                Options.RequestUrl = Configuration.GetSection("UrwayPayment:RequestUrl").Value;
                Options.MerchantKey = Configuration.GetSection("UrwayPayment:MerchantKey").Value;
                Options.TerminalId = Configuration.GetSection("UrwayPayment:TerminalId").Value;
                Options.TerminalPassword = Configuration.GetSection("UrwayPayment:TerminalPassword").Value;
                Options.BillingEmail = Configuration.GetSection("UrwayPayment:BillingEmail").Value;
                Options.DefalutIpAddress = Configuration.GetSection("UrwayPayment:DefalutIpAddress").Value;
            });

            services.Configure<TelegramApiConfiguration>(Configuration.GetSection("Telegram"));

            services.Configure<GrubtechConfig>(Configuration.GetSection("Grubtech"));

            services.Configure<FoodicsConfig>(Configuration.GetSection("Foodics"));

            services.Configure<EssalyConfig>(Configuration.GetSection("Essaly"));

            /*            if (Configuration.GetSection("ExcludedMobileNumbers").Exists())
                        {
                            string[] excludedMobileNumbers = Configuration.GetSection("ExcludedMobileNumbers").Get<string[]>();

                            Application.ExcludedMobileNumbers = excludedMobileNumbers;
                        }*/

            string googleApplicationCredentials = Encoding.UTF8.GetString(Convert.FromBase64String(Configuration["GoogleApplicationCredentials"]));

            services.Configure<GoogleApplicationCredentials>(options => options.CredentialsJson = googleApplicationCredentials);

            FirebaseApp.Create(
                new AppOptions()
                {
                    Credential = GoogleCredential.FromJson(googleApplicationCredentials)
                }
            );

            services.AddIbanNet();

            services.AddTransient<IAccountService, AccountService>();
            services.AddTransient<IApiKeysCacheService, ApiKeysCacheService>();
            services.AddTransient<IApiKeysService, ApiKeysService>();
            services.AddTransient<IAppService, AppService>();
            services.AddTransient<IBranchesRepository, BranchesRepository>();
            services.AddTransient<ICaptainsAccountsService, CaptainsAccountsService>();
            services.AddTransient<ICaptainsAvailabilityService, CaptainsAvailabilityService>();
            services.AddTransient<ICaptainsFeesCalculator, CaptainsFeesCalculator>();
            services.AddTransient<CITCService>();
            services.AddTransient<IClaimsPrincipalFactory, DefaultClaimsPrincipalFactory>();
            services.AddTransient<IClientsAccountsService, ClientsAccountsService>();
            services.AddTransient<IClientRefundService, ClientRefundService>();
            services.AddTransient<IComplexQueriesRepository, ComplexQueriesRepository>();
            services.AddSingleton(Configuration);
            services.AddTransient(typeof(IDatabaseRepository<>), typeof(DatabaseRepository<>));
            services.AddTransient<IDeletionTransactionalRepository, DeletionTransactionalRepository>();
            services.AddTransient<IEmailSender, GoogleMailSender>();
            services.AddTransient<IEmailVerificationService, EmailVerificationService>();
            services.AddTransient<IEncryptionService, EncryptionService>();
            services.AddTransient<EssalyService>();
            services.AddTransient<IFeesCalculator, FeesCalculator>();
            services.AddTransient<IFilesService, FilesService>();
            services.AddTransient<GoogleDriveService>();
            services.AddTransient<GoogleReCaptchaService>();
            services.AddTransient<IGeoService, GeoService>();
            services.AddTransient<FoodicsApiService>();
            services.AddTransient<GrubtechApiService>();
            services.AddTransient<IGrubtechBranchesRepository, GrubtechBranchesRepository>();
            services.AddSingleton<HubAccountFilter>();
            services.AddTransient<IJwtFactory, JwtFactory>();
            services.AddTransient<ILocalizationService, LocalizationService>();
            services.AddTransient<IImportProductsService, ImportProductsService>();
            services.AddTransient<INotificationService, FirebaseNotificationService>();
            services.AddTransient<INotificationStorageService, NotificationStorageService>();
            services.AddTransient<IOrdersGateaway, OrdersGateaway>();
            services.AddTransient<IOrdersDispatcher, OrdersDispatcher>();
            services.AddTransient<IOrdersRatingsRepository, OrdersRatingsRepository>();
            services.AddTransient<IOrdersTransactionalRepository, OrdersTransactionalRepository>();
            services.AddSingleton<PagedListRenderOptions>();
            services.AddTransient<IPayoutService, STCPayPayoutService>();
            services.AddTransient<ISmsService, NewFourJawalySmsService>();
            services.AddTransient<ISmsVerificationService, SmsVerificationService>();
            services.AddTransient<IRedisStorageRepository, RedisStorageRepository>();
            services.AddTransient<IReportsService, ReportsService>();
            services.AddTransient<IStorageService, AwsStorageService>();
            services.AddTransient<IStoresRepository, StoresRepository>();
            services.AddSingleton<IStringLocalizer<SharedResource>, CustomStringLocalizer<SharedResource>>();
            services.AddSingleton<IStringLocalizer<BackgroundServicesResources>, BackgroundServicesStringLocalizer<BackgroundServicesResources>>();
            services.AddSingleton<SchedulerInitiatorHostedService>();
            services.AddHostedService<HostedServiceController<SchedulerInitiatorHostedService>>();
            services.AddSingleton<SharedViewLocalizer>();
            services.AddSingleton<ISupportChatsRepository, SupportChatsRepository>();
            services.AddSingleton<IRedisDatabaseRepository, RedisDatabaseRepository>();
            services.AddTransient<TelegramApiService>();
            services.AddSingleton<ITransactionsRepository, TransactionsRepository>();
            services.AddTransient<TransportGeneralAuthorityService>();
            services.AddTransient<UrwayPaymentService>();
            services.AddSingleton<IUserIdProvider, DatabaseIdUserIdProvider>();
            services.AddScoped<LogModelFilter>();
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, IServiceProvider serviceProvider)
        {
            GlobalConfiguration.Configuration.UseActivator(new HangfireServiceActivator(serviceProvider));

            /*            using (var connection = JobStorage.Current.GetConnection())
                        {
                            foreach (var recurringJob in connection.GetRecurringJobs())
                            {
                                RecurringJob.RemoveIfExists(recurringJob.Id);
                            }
                        }*/

            app.UseForwardedHeaders();

            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();

            app.UseCookiePolicy();

            var options = app.ApplicationServices.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;

            app.UseRequestLocalization(options);

            app.UseStaticFiles();

            //app.UseSpaStaticFiles();

            app.UseRouting();

            if (env.IsDevelopment())
            {
                app.UseCors("AllowLocalDevelopmentCors");
            }

            app.UseAuthentication();

            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapAreaControllerRoute(
                  name: "foodics",
                  areaName: "Foodics",
                  pattern: "Foodics/{controller}/{action}/{id?}");

                endpoints.MapAreaControllerRoute(
                  name: "grubtechOrders",
                  areaName: "Grubtech",
                  pattern: "Grubtech/{controller}/{id?}/{action}",
                  defaults: new { controller = "Orders" });

                endpoints.MapAreaControllerRoute(
                  name: "grubtechMenus",
                  areaName: "Grubtech",
                  pattern: "Grubtech/{controller}/{menuId?}/items/{itemId?}/availability",
                  defaults: new { controller = "Menus", action = "ItemsAvailability" });

                endpoints.MapAreaControllerRoute(
                  name: "grubtech",
                  areaName: "Grubtech",
                  pattern: "Grubtech/{controller}/{action=Index}/{id?}");

                endpoints.MapAreaControllerRoute(
                  name: "essaly",
                  areaName: "Essaly",
                  pattern: "Essaly/{controller}/{action}/{id?}");

                endpoints.MapAreaControllerRoute(
                  name: "captains",
                  areaName: "Captains",
                  pattern: "Captains/{controller}/{action}/{id?}");

                endpoints.MapAreaControllerRoute(
                  name: "clients",
                  areaName: "Clients",
                  pattern: "Clients/{controller}/{action}/{id?}");

                endpoints.MapAreaControllerRoute(
                  name: "employees",
                  areaName: "Employees",
                  pattern: "Employees/{controller}/{action}/{id?}");

                endpoints.MapAreaControllerRoute(
                  name: "partners",
                  areaName: "Partners",
                  pattern: "Partners/{controller}/{action}/{id?}");

                endpoints.MapAreaControllerRoute(
                  name: "operators",
                  areaName: "Operators",
                  pattern: "Operators/{controller}/{action}/{id?}");

                endpoints.MapAreaControllerRoute(
                  name: "captainsManagement",
                  areaName: "captainsManagement",
                  pattern: "CaptainsManagement/{controller}/{action}/{id?}");

                /*                endpoints.MapAreaControllerRoute(
                                  name: "managers",
                                  areaName: "Managers",
                                  pattern: "Managers/{controller}/{action}/{id?}");*/

                endpoints.MapRazorPages();

                endpoints.MapHub<AdminsSupportChatHub>("/Hub/AdminsSupportChat");

                endpoints.MapHub<PartnersEmployeesSupportChatHub>("/Hub/PartnersEmployeesSupportChat");

                endpoints.MapHub<CaptainsChatHub>("/Hub/CaptainsChat");

                endpoints.MapHub<CaptainsSupportChatHub>("/Hub/CaptainsSupportChat");

                endpoints.MapHub<ClientsChatHub>("/Hub/ClientsChat");

                endpoints.MapHub<ClientsSupportChatHub>("/Hub/ClientsSupportChat");
            });

            /*            app.Map("/Management", spaApp =>
                        {
                            spaApp.UseSpa(spa =>
                            {
                                spa.Options.SourcePath = "wwwroot/Management";
                                spa.Options.DevServerPort = 8080;
                                spa.Options.PackageManagerCommand = "flutter run -d web-server --web-port 8080";
                            });
                        });*/



            app.Map("/ManagersOperations", spaApp =>
            {
                spaApp.UseSpa(spa =>
                {
                    spa.Options.SourcePath = "wwwroot/ManagersOperations";
                    spa.Options.DefaultPageStaticFileOptions = new StaticFileOptions
                    {
                        FileProvider = new PhysicalFileProvider(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "ManagersOperations"))
                    };
                    /*                    spa.Options.DevServerPort = 8080;
                                        spa.Options.PackageManagerCommand = "flutter run -d web-server --web-port 8080";*/
                });
            });

            app.Map("/Operations", spaApp =>
            {
                spaApp.UseSpa(spa =>
                {
                    spa.Options.SourcePath = "wwwroot/Operations";
                    spa.Options.DefaultPageStaticFileOptions = new StaticFileOptions
                    {
                        FileProvider = new PhysicalFileProvider(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Operations"))
                    };

                    /*                    spa.Options.DevServerPort = 8080;
                                        spa.Options.PackageManagerCommand = "flutter run -d web-server --web-port 8080";*/
                });
            });
        }
    }
}
