using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using X.PagedList;

namespace HumHum.Backend.Areas.Admins.Pages.Captains
{
    public class AttendanceRecordModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<Captain> captainsRepository;
        private readonly IDatabaseRepository<CaptainAttendanceRecord> attendanceRecordsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "id")]
        public string Id { get; set; } = "";

        [FromQuery(Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; } = 10;

        [FromQuery(Name = "from")]
        public DateTime? From { get; set; }

        [FromQuery(Name = "to")]
        public DateTime? To { get; set; }

        public UserInfo Captain { get; set; }

        public PagingViewModel<CaptainAttendanceRecord> ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public AttendanceRecordModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<Captain> captainsRepository,
            IDatabaseRepository<CaptainAttendanceRecord> attendanceRecordsRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.captainsRepository = captainsRepository;
            this.attendanceRecordsRepository = attendanceRecordsRepository;
            this.localizer = localizer;

            var claims = httpContext.HttpContext.User;

            LoggedInAdmin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Const.Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Const.Parameters.PhotoUrl).Value,
            };
        }

        public async Task<IActionResult> OnGet([FromServices] ILogger<AttendanceRecordModel> logger)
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

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Captains/Index", new { area = "Admins" });
            }

            ObjectId captainId = new ObjectId(Id);

            FilterDefinition<Captain> captainFilter = Builders<Captain>.Filter.Eq(c => c.Id, captainId);

            ProjectionDefinition<Captain, UserInfo> captainProjection = Builders<Captain>.Projection.As<UserInfo>();

            Captain = await captainsRepository.GetOneAsAsync(captainFilter, captainProjection);

            if (Captain == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorCaptainNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "Captains/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            FilterDefinition<CaptainAttendanceRecord> filter = Builders<CaptainAttendanceRecord>.Filter.Eq(ca => ca.CaptainId, captainId);

            if (From != null && To != null && From.Value >= To.Value)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorDateRange"],
                    TargetArea = "Admins",
                    TargetPage = "Captains/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            if (From != null)
            {
                DateTime fromUtc = From.Value.ConvertTimeToUtc(Const.Application.LocalTimeZoneIdentifier);

                filter &= Builders<CaptainAttendanceRecord>.Filter.Gt(ca => ca.EventTime, fromUtc);
            }

            if (To != null)
            {
                DateTime toUtc = To.Value.ConvertTimeToUtc(Const.Application.LocalTimeZoneIdentifier);

                filter &= Builders<CaptainAttendanceRecord>.Filter.Lt(ca => ca.EventTime, toUtc);
            }

            (long count, IReadOnlyList<CaptainAttendanceRecord> documents) results = await attendanceRecordsRepository
                .GetManyAsync<CaptainAttendanceRecord>(CurrentPage, PageSize, filter, null);

            ViewModel = new PagingViewModel<CaptainAttendanceRecord>()
            {
                Items = results.documents,
                PagedItems = new StaticPagedList<CaptainAttendanceRecord>(results.documents, CurrentPage, PageSize, (int)results.count),
                Count = (int)results.count
            };

            return Page();
        }
    }
}
