using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Admins.Clients;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages.Clients
{
    public class ClientDetailsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IComplexQueriesRepository repository;

        public GeoConfiguration GeoConfiguration { get; set; }

        [FromQuery(Name = "id")]
        public string Id { get; set; } = "";

        public ClientViewModel ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public ClientDetailsModel(IDatabaseRepository<Admin> adminsRepository,
            IComplexQueriesRepository repository,
            IOptions<GeoConfiguration> geoConfiguration,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.repository = repository;
            this.GeoConfiguration = geoConfiguration.Value;

            var claims = httpContext.HttpContext.User;

            LoggedInAdmin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Const.Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Const.Parameters.PhotoUrl).Value,
            };
        }

        public async Task<IActionResult> OnGet([FromServices] IStringLocalizer<SharedResource> localizer)
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.ClientsPermission);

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
                return RedirectToPage("/Clients/Index", new { area = "Admins" });
            }

            ObjectId clientId = new ObjectId(Id);

            FilterDefinition<Client> filter = Builders<Client>.Filter.Eq(c => c.Id, clientId);

            ViewModel = await repository.GetClientAsync(filter);

            if (ViewModel == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorClientNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "Clients/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            return Page();
        }
    }
}
