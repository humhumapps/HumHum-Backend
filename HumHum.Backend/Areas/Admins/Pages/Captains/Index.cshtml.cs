using Hangfire;
using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Admins.Reports;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Shared.Captains;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;
using X.PagedList;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Admins.Pages.Captains
{
    public class IndexModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<CaptainDocumentCategory> documentsCategoriesRepository;
        private readonly IDatabaseRepository<City> citiesRepository;
        private readonly IDatabaseRepository<Company> companiesRepository;
        private readonly IDatabaseRepository<Employee> employeesRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        public GeoConfiguration GeoConfiguration { get; set; }

        [FromQuery(Name = "search")]
        public string Search { get; set; } = "";

        [FromQuery(Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; } = 10;

        [FromQuery(Name = "status")]
        public string Status { get; set; } = "";

        [FromQuery(Name = "captainsSalaries")]
        public string CaptainsSalaries { get; set; } = "";

        [FromQuery(Name = "idType")]
        public string IdType { get; set; } = "";

        [FromQuery(Name = "captainType")]
        public string CaptainType { get; set; } = "";

        [FromQuery(Name = "accountStatus")]
        public string AccountStatus { get; set; } = "";

        public PagingViewModel<CaptainViewModel> ViewModel { get; set; }

        public IDictionary<RedisKey, RedisValue> VerificationCodes { get; set; } = new Dictionary<RedisKey, RedisValue>();

        public List<City> Cities { get; set; }

        public List<CompanyViewModel> Companies { get; set; }

        public List<CaptainDocumentCategory> DocumentsCategories { get; set; }

        public List<EmployeeViewModel> Employees { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public IndexModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<CaptainDocumentCategory> documentsCategoriesRepository,
            IDatabaseRepository<City> citiesRepository,
            IDatabaseRepository<Company> companiesRepository,
            IDatabaseRepository<Employee> employeesRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.documentsCategoriesRepository = documentsCategoriesRepository;
            this.citiesRepository = citiesRepository;
            this.companiesRepository = companiesRepository;
            this.employeesRepository = employeesRepository;
            this.localizer = localizer;

            var claims = httpContext.HttpContext.User;

            LoggedInAdmin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Const.Parameters.PhotoUrl).Value,
            };
        }

        public async Task<IActionResult> OnGet([FromServices] IOptions<GeoConfiguration> geoConfiguration,
            [FromServices] IComplexQueriesRepository complexRepository,
            [FromServices] IRedisStorageRepository redis)
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.CaptainsPermission);

            if (isAuthorized != true)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorUnAuthorizedAccess"],
                    TargetArea = "Admins",
                    TargetPage = "/Account/Logout"
                };

                return RedirectToPage(pageName: "/Message", routeValues: messageModel);
            }

            GeoConfiguration = geoConfiguration.Value;

            Cities = await citiesRepository.GetAllAsync();

            FilterDefinition<Company> captainsCompaniesFilter = Builders<Company>.Filter.Eq(c => c.AccountType, CompanyAccountType.CaptainsCompany);

            ProjectionDefinition<Company, CompanyViewModel> companyProjection = Builders<Company>.Projection.As<CompanyViewModel>();

            Companies = await companiesRepository.GetManyAsAsync(captainsCompaniesFilter, companyProjection);

            DocumentsCategories = await documentsCategoriesRepository.GetAllAsync();

            FilterDefinition<Employee> employeesFilter = Builders<Employee>.Filter.Empty;

            ProjectionDefinition<Employee, EmployeeViewModel> employeesProjection = Builders<Employee>.Projection.As<EmployeeViewModel>();

            Employees = await employeesRepository.GetManyAsAsync(employeesFilter, employeesProjection);

            FilterDefinition<Captain> captainsFilter;

            if (string.IsNullOrWhiteSpace(Search))
            {
                captainsFilter = Builders<Captain>.Filter.Empty;
            }
            else
            {
                captainsFilter = Builders<Captain>.Filter.Where(c => c.Name.Contains(Search) || c.MobileNumber.Contains(Search) || c.Email.Contains(Search) || c.IdNumber.Contains(Search) || c.VehicleNumber.Contains(Search) || c.LicensePlateLetters.Contains(Search) || c.LicensePlateNumbers.Contains(Search));
            }

            switch (Status)
            {
                case "online":
                    int captainLastLocationUpdateLimit = (int)await redis.GetRedisValueAsync(nameof(SettingsViewModel.CaptainLastLocationUpdateLimit), 30);

                    DateTime lastLocationTime = DateTime.UtcNow - TimeSpan.FromMinutes(captainLastLocationUpdateLimit);

                    Expression<Func<Captain, bool>> onlineFilter = c => c.Availability == true && c.Location != null && c.LastLocationUpdate >= lastLocationTime;
                    captainsFilter = onlineFilter & captainsFilter;
                    break;
                case "offline":
                    Expression<Func<Captain, bool>> offlineFilter = c => c.Availability == false;
                    captainsFilter = offlineFilter & captainsFilter;
                    break;
                case "receivedOrder":
                    Expression<Func<Captain, bool>> receivedOrderFilter = c => c.CurrentOrders.Count > 0;
                    captainsFilter = receivedOrderFilter & captainsFilter;
                    break;
                case "notReceivedOrder":
                    Expression<Func<Captain, bool>> notReceivedOrderFilter = c => c.CurrentOrders.Count == 0;
                    captainsFilter = notReceivedOrderFilter & captainsFilter;
                    break;
                default:
                    break;
            }

            switch (CaptainsSalaries)
            {
                case "captainsWithSalaries":
                    Expression<Func<Captain, bool>> captainsWithSalariesFilter = c => c.HasSalary;
                    captainsFilter = captainsWithSalariesFilter & captainsFilter;
                    break;
                case "captainsWithoutSalaries":
                    Expression<Func<Captain, bool>> captainsWithoutSalariesFilter = c => !c.HasSalary;
                    captainsFilter = captainsWithoutSalariesFilter & captainsFilter;
                    break;
                default:
                    break;
            }

            switch (IdType)
            {
                case "citizen":
                    Expression<Func<Captain, bool>> citizenFilter = c => c.IdNumber.StartsWith("1") || c.IdNumber.StartsWith("١");
                    captainsFilter = citizenFilter & captainsFilter;
                    break;
                case "resident":
                    Expression<Func<Captain, bool>> residentFilter = c => c.IdNumber.StartsWith("2") || c.IdNumber.StartsWith("٢");
                    captainsFilter = residentFilter & captainsFilter;
                    break;
                default:
                    break;
            }

            switch (CaptainType)
            {
                case "normalCaptains":
                    Expression<Func<Captain, bool>> normalCaptainsFilter = c => c.CompanyId == null;
                    captainsFilter = normalCaptainsFilter & captainsFilter;
                    break;
                case "companiesCaptains":
                    Expression<Func<Captain, bool>> operatingCompaniesFilter = c => c.CompanyId != null;
                    captainsFilter = operatingCompaniesFilter & captainsFilter;
                    break;
                default:
                    if (!string.IsNullOrWhiteSpace(CaptainType) && CaptainType != "all" && ObjectId.TryParse(CaptainType, out ObjectId companyId))
                    {
                        Expression<Func<Captain, bool>> operatingCompanyFilter = c => c.CompanyId == companyId;
                        captainsFilter = operatingCompanyFilter & captainsFilter;
                    }
                    break;
            }

            switch (AccountStatus)
            {
                case "active":
                    Expression<Func<Captain, bool>> activeAccountFilter = c => c.AccountStatus == DataModels.AccountStatus.Active;
                    captainsFilter = activeAccountFilter & captainsFilter;
                    break;
                case "pending":
                    Expression<Func<Captain, bool>> pendingAccountFilter = c => c.AccountStatus == DataModels.AccountStatus.Pending;
                    captainsFilter = pendingAccountFilter & captainsFilter;
                    break;
                case "blocked":
                    Expression<Func<Captain, bool>> blockedAccountFilter = c => c.AccountStatus == DataModels.AccountStatus.Blocked;
                    captainsFilter = blockedAccountFilter & captainsFilter;
                    break;
                default:
                    break;
            }

            (long count, IReadOnlyList<CaptainViewModel> documents) results = await complexRepository
                .GetCaptainsAsync(CurrentPage, PageSize, captainsFilter);

            List<CaptainViewModel> captains = results.documents.ToList();

            captains.ForEach(c => c.Documents
                .ForEach(d => d.DocumentCategory = DocumentsCategories.FirstOrDefault(category => category.Id == d.CategoryId)));

            ViewModel = new PagingViewModel<CaptainViewModel>()
            {
                Items = results.documents,
                PagedItems = new StaticPagedList<CaptainViewModel>(captains, CurrentPage,
                PageSize, (int)results.count),
                Count = (int)results.count
            };

            RedisKey[] verificationCodesKeys = ViewModel.Items.Select(c =>
            {
                string verificationCodeKey = string.Format(CultureInfo.InvariantCulture, "{0}_{1}_verification_code", "captain", c.MobileNumber);

                return new RedisKey(verificationCodeKey);
            }).ToArray();

            VerificationCodes = await redis.GetRedisValuesAsync(verificationCodesKeys);

            return Page();
        }


        public async Task<IActionResult> OnGetExport([FromServices] IReportsService reportsService)
        {
            ReportViewModel reportViewModel = new ReportViewModel()
            {
                ReportType = ReportType.CaptainsAccountingReport,
            };

            ReportResultViewModel report = await reportsService.GetCaptainsReport(reportViewModel);

            if (report.File.Position != 0)
            {
                report.File.Seek(0, SeekOrigin.Begin);
            }

            return File(report.File, Formats.ExcelSheetMimeType, report.FileName);
        }

        public async Task<IActionResult> OnPostDelete([FromForm] string Id,
           [FromServices] IDatabaseRepository<Captain> captainsRepository,
           [FromServices] IDeletionTransactionalRepository deletionRepository,
           [FromServices] IStorageService storageService)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorCaptainNotFound"],
                TargetArea = "Admins",
                TargetPage = "Captains/Index"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId captainId = new ObjectId(Id);

            FilterDefinition<Captain> filter = Builders<Captain>.Filter.Eq(c => c.Id, captainId);

            Captain captain = await captainsRepository.GetOneAsync(filter);

            if (captain == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            FilterDefinition<BsonDocument> deleteionFilter = Builders<BsonDocument>.Filter.Eq("_id", captainId);

            DatabaseOperationResult operationResult = await deletionRepository.DeleteAsync<Captain>(deleteionFilter);

            if (operationResult.Result)
            {
                string fileName = captain.ProfilePhoto.Split("/").Last();

                await storageService.DeleteFilesAsync(storageService
                                    .GetConfiguration().CaptainsContainer, fileName);

                BackgroundJob.Enqueue(() => storageService.DeleteFilesAsync(storageService
                    .GetConfiguration().CaptainsDocumentsContainer, Id));

                return RedirectToPage("/Captains/Index", new { area = "Admins" });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
