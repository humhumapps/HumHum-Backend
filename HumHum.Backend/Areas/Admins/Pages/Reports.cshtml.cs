using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Admins.Reports;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Admins.Pages
{
    public class ReportsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [BindProperty]
        public ReportViewModel ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public ReportsModel(IDatabaseRepository<Admin> adminsRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.localizer = localizer;

            var claims = httpContext.HttpContext.User;

            LoggedInAdmin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Parameters.PhotoUrl).Value,
            };
        }

        public Task<IActionResult> OnGet()
        {
            return LoadAdmin();
        }

        public async Task<IActionResult> OnPost([FromServices] IReportsService reportsService,
            [FromServices] IEmailSender emailSender)
        {
            if (!TryValidateModel(ViewModel))
            {
                return await LoadAdmin();
            }

            ReportResultViewModel report;

            switch (ViewModel.ReportType)
            {
                case ReportType.OrdersReport:
                case ReportType.RevenuesReport:
                    report = await reportsService.GetOrdersReport(ViewModel);
                    break;
                case ReportType.ContractedStoresAccountingReport:
                    report = await reportsService.GetContractedStoresReport(ViewModel);
                    break;
                case ReportType.CaptainsAccountingReport:
                    report = await reportsService.GetCaptainsReport(ViewModel);
                    break;
                case ReportType.StoresAccountingReport:
                    report = await reportsService.GetStoresReport(ViewModel);
                    break;
                case ReportType.OneCaptainAccountingReport:
                    report = await reportsService.GetOneCaptainReport(ViewModel);
                    break;
                case ReportType.OneStoreAccountingReport:
                    report = await reportsService.GetOneStoreReport(ViewModel);
                    break;
                default:
                    ModelState.AddModelError(string.Empty, localizer["errorInvalidReportType"]);

                    return await LoadAdmin();
            }

            if (ViewModel.EmailReport)
            {
                if (report.File.Position != 0)
                {
                    report.File.Seek(0, SeekOrigin.Begin);
                }

                MailAttachment[] mailAttachments = new MailAttachment[]
                {
                    new MailAttachment()
                    {
                        FileName = report.FileName,
                        ContentType = report.MimeType,
                        FileContent = report.File
                    }
                };

                bool result = await emailSender.SendEmailsAsync(report.Title, null, mailAttachments, ViewModel.Emails);

                if (!result)
                {
                    ModelState.AddModelError(string.Empty, localizer["errorSendReportByEmail"]);

                    return await LoadAdmin();
                }
            }

            foreach (var modelValue in ModelState.Values)
            {
                modelValue.Errors.Clear();
            }

            if (ViewModel.DownloadReport)
            {
                if (report.File.Position != 0)
                {
                    report.File.Seek(0, SeekOrigin.Begin);
                }

                ViewModel = new ReportViewModel();

                return File(report.File, Formats.ExcelSheetMimeType, report.FileName);
            }

            ViewModel = new ReportViewModel();

            await report.File.DisposeAsync();

            return await LoadAdmin();
        }

        private async Task<IActionResult> LoadAdmin()
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.ReportsPermission);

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

            return Page();
        }

        public async Task<JsonResult> OnGetCaptains([FromServices] IDatabaseRepository<Captain> captainsRepository,
            string search, int page = 1, int pageSize = 50)
        {
            Expression<Func<Captain, bool>> captainsFilter;

            if (string.IsNullOrWhiteSpace(search))
            {
                captainsFilter = c => c.EnableNotifications;
            }
            else
            {
                captainsFilter = c => c.EnableNotifications && (c.Name.Contains(search) || c.MobileNumber.Contains(search)
                    || c.Email.Contains(search) || c.IdNumber.Contains(search) || c.VehicleNumber.Contains(search) || c.LicensePlateLetters.Contains(search)
                    || c.LicensePlateNumbers.Contains(search));
            }

            ProjectionDefinition<Captain, UserInfo> projection = Builders<Captain>.Projection.As<UserInfo>();

            (long count, IReadOnlyList<UserInfo> documents) captains = await captainsRepository
                .GetManyAsync(page, pageSize, captainsFilter, projection);

            double pagesCount = captains.count / pageSize;

            bool more = page < Math.Ceiling(pagesCount);

            PaginationModel model = new PaginationModel()
            {
                Results = captains.documents.Select(c => new UserPaginationItem()
                {
                    Id = c.Id,
                    Text = $"{c.Name} - {c.MobileNumber}"
                }),
                Pagination = new Dictionary<string, bool>
                {
                    { "more" , more }
                }
            };

            return new JsonResult(model);
        }

        public async Task<JsonResult> OnGetStores([FromServices] IDatabaseRepository<Store> storesRepository,
            [FromQuery] string search, [FromQuery] int page, [FromQuery] int pageSize, [FromQuery] string lang = Application.ArabicLanguage)
        {
            Expression<Func<Store, bool>> storesFilter;

            if (string.IsNullOrWhiteSpace(search))
            {
                storesFilter = s => true;
            }
            else
            {
                storesFilter = s => s.ArabicName.Contains(search) || s.EnglishName.Contains(search);
            }

            ProjectionDefinition<Store, Store> projection = Builders<Store>.Projection
                .Include(s => s.ArabicName)
                .Include(s => s.EnglishName);

            (long count, IReadOnlyList<Store> documents) stores = await storesRepository
                .GetManyAsync(page, pageSize, storesFilter, projection);

            double pagesCount = stores.count / pageSize;

            bool more = page < Math.Ceiling(pagesCount);

            Func<Store, PaginationItem> expression;

            if (lang == Application.ArabicLanguage)
            {
                expression = s => new PaginationItem()
                {
                    Id = s.Id,
                    Text = s.ArabicName
                };
            }
            else
            {
                expression = s => new PaginationItem()
                {
                    Id = s.Id,
                    Text = s.EnglishName
                };
            }

            PaginationModel model = new PaginationModel()
            {
                Results = stores.documents.Select(expression),
                Pagination = new Dictionary<string, bool>
                {
                    { "more" , more }
                }
            };

            return new JsonResult(model);
        }
    }
}
