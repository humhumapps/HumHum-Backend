using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.TechnicalSupport;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages.TechnicalSupport
{
    public class ClientsSupportTicketsSubcategoriesModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<ClientSupportTicketCategory> supportTicketsCategoriesRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "id")]
        public string Id { get; set; } = "";

        [BindProperty]
        public ClientSupportTicketSubcategory ShowViewModel { get; set; }

        [BindProperty]
        public AddSupportTicketSubcategoryViewModel AddSubcategoryViewModel { get; set; }

        [BindProperty]
        public EditSupportTicketSubcategoryViewModel EditSubcategoryViewModel { get; set; }

        public ClientSupportTicketCategory ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public ClientsSupportTicketsSubcategoriesModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<ClientSupportTicketCategory> supportTicketsCategoriesRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.supportTicketsCategoriesRepository = supportTicketsCategoriesRepository;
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

        public async Task<IActionResult> OnGet()
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.ClientsTechnicalSupportPermission);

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

            ObjectId supportTicketCategoryId = new ObjectId(Id);

            FilterDefinition<ClientSupportTicketCategory> filter = Builders<ClientSupportTicketCategory>.Filter.Eq(s => s.Id, supportTicketCategoryId);

            ClientSupportTicketCategory supportTicketCategory = await supportTicketsCategoriesRepository.GetOneAsync(filter);

            if (supportTicketCategory == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorCategoryNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "TechnicalSupport/ClientsSupportTicketsCategories"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            supportTicketCategory.Subcategories = supportTicketCategory.Subcategories.OrderBy(s => s.Position).ToList();

            ViewModel = supportTicketCategory;

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(AddSubcategoryViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId supportTicketCategoryId = new ObjectId(AddSubcategoryViewModel.SupportTicketCategoryId);

            FilterDefinition<ClientSupportTicketCategory> filter = Builders<ClientSupportTicketCategory>.Filter.Eq(s => s.Id, supportTicketCategoryId);

            ClientSupportTicketCategory supportTicketCategory = await supportTicketsCategoriesRepository.GetOneAsync(filter);

            if (supportTicketCategory == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCategoryNotFound" , localizer["errorCategoryNotFound"].Value }
                };

                return new JsonResult(response);
            }

            ClientSupportTicketSubcategory subcategory = new ClientSupportTicketSubcategory()
            {
                Id = ObjectId.GenerateNewId(),
                ArabicName = AddSubcategoryViewModel.ArabicName,
                EnglishName = AddSubcategoryViewModel.EnglishName,
                Position = AddSubcategoryViewModel.Position
            };

            UpdateDefinition<ClientSupportTicketCategory> update = Builders<ClientSupportTicketCategory>.Update.Push(s => s.Subcategories, subcategory);

            DatabaseOperationResult operationResult = await supportTicketsCategoriesRepository.UpdateOneAsync(filter, update);

            if (operationResult.Result)
            {
                response.Result = true;

                return new JsonResult(response);
            }
            else
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral", localizer["errorGeneral"] }
                };

                return new JsonResult(response);
            }
        }

        public async Task<JsonResult> OnPostEdit([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(EditSubcategoryViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId supportTicketCategoryId = new ObjectId(EditSubcategoryViewModel.SupportTicketCategoryId);

            FilterDefinition<ClientSupportTicketCategory> filter = Builders<ClientSupportTicketCategory>
                .Filter.Eq(s => s.Id, supportTicketCategoryId);

            ClientSupportTicketCategory supportTicketCategory = await supportTicketsCategoriesRepository.GetOneAsync(filter);

            if (supportTicketCategory == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCategoryNotFound" , localizer["errorCategoryNotFound"].Value }
                };

                return new JsonResult(response);
            }

            ObjectId subcategoryId = new ObjectId(EditSubcategoryViewModel.Id);

            ClientSupportTicketSubcategory subcategory = supportTicketCategory.Subcategories.FirstOrDefault(sc => sc.Id == subcategoryId);

            if (subcategory == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorSubcategoryNotFound" , localizer["errorSubcategoryNotFound"].Value }
                };

                return new JsonResult(response);
            }

            subcategory = new ClientSupportTicketSubcategory()
            {
                Id = subcategoryId,
                ArabicName = EditSubcategoryViewModel.ArabicName,
                EnglishName = EditSubcategoryViewModel.EnglishName,
                Position = EditSubcategoryViewModel.Position
            };

            filter = Builders<ClientSupportTicketCategory>
                .Filter.Where(s => s.Id == supportTicketCategoryId && s.Subcategories.Any(sc => sc.Id == subcategoryId));

            UpdateDefinition<ClientSupportTicketCategory> update = Builders<ClientSupportTicketCategory>.Update
                .Set(s => s.Subcategories[-1], subcategory);

            DatabaseOperationResult operationResult = await supportTicketsCategoriesRepository.UpdateOneAsync(filter, update);

            if (operationResult.Result)
            {
                response.Result = true;

                return new JsonResult(response);
            }
            else
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorGeneral", localizer["errorGeneral"] }
                };

                return new JsonResult(response);
            }
        }

        public async Task<IActionResult> OnPostDelete([FromForm] string Id,
            [FromForm] string CategoryId)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorSubcategoryNotFound"],
                TargetArea = "Admins",
                TargetPage = "/TechnicalSupport/ClientsSupportTicketsCategories"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId supportTicketCategoryId = new ObjectId(CategoryId);

            ObjectId subcategoryId = new ObjectId(Id);

            FilterDefinition<ClientSupportTicketCategory> filter = Builders<ClientSupportTicketCategory>.Filter
                .Where(s => s.Id == supportTicketCategoryId);

            ClientSupportTicketCategory supportTicketCatgeory = await supportTicketsCategoriesRepository.GetOneAsync(filter);

            if (supportTicketCatgeory == null)
            {
                messageModel.Message = localizer["errorCategoryNotFound"];

                return RedirectToPage("/Message", messageModel);
            }

            ClientSupportTicketSubcategory subcategory = supportTicketCatgeory.Subcategories.FirstOrDefault(p => p.Id == subcategoryId);

            if (subcategory == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            UpdateDefinition<ClientSupportTicketCategory> update = Builders<ClientSupportTicketCategory>.Update
                .PullFilter(s => s.Subcategories, sc => sc.Id == subcategoryId);

            DatabaseOperationResult operationResult = await supportTicketsCategoriesRepository.UpdateOneAsync(filter, update);

            if (operationResult.Result)
            {
                return RedirectToPage("/TechnicalSupport/ClientsSupportTicketsSubcategories", new { area = "Admins", id = CategoryId });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
