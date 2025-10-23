using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.Services;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Stores;
using HumHum.Backend.ViewModels.Shared.Captains;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages.Stores
{
    public class BranchesModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<Store> storesRepository;
        private readonly IDatabaseRepository<Employee> employeesRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        public GeoConfiguration GeoConfiguration { get; set; }

        [FromQuery(Name = "id")]
        public string Id { get; set; } = "";

        [FromQuery(Name = "city")]
        public string City { get; set; }

        [BindProperty]
        public BranchViewModel ShowViewModel { get; set; }

        [BindProperty]
        public AddBranchViewModel AddBranchViewModel { get; set; }

        [BindProperty]
        public EditBranchViewModel EditBranchViewModel { get; set; }

        public BranchesViewModel ViewModel { get; set; }

        public List<EmployeeViewModel> Employees { get; set; }

        public List<City> Cities { get; set; }

        public List<WorkScheduleCategory> WorkSchedulesCategories { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public BranchesModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<Store> storesRepository,
            IDatabaseRepository<Employee> employeesRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.storesRepository = storesRepository;
            this.employeesRepository = employeesRepository;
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

        public async Task<IActionResult> OnGet([FromServices] IOptions<GeoConfiguration> geoConfiguration,
            [FromServices] IDatabaseRepository<City> citiesRepository,
            [FromServices] IDatabaseRepository<WorkScheduleCategory> workScheduleRepository,
            [FromServices] IStoresRepository storesRepository)
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.BranchesPermission);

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

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Stores/Index", new { area = "Admins" });
            }

            var employeesFilter = Builders<Employee>.Filter.Empty;

            var employeesProjection = Builders<Employee>.Projection.As<EmployeeViewModel>();

            Employees = await employeesRepository.GetManyAsAsync(employeesFilter, employeesProjection);

            Cities = await citiesRepository.GetAllAsync();

            WorkSchedulesCategories = await workScheduleRepository.GetAllAsync();

            ObjectId storeId = new ObjectId(Id);

            FilterDefinition<Store> filter = Builders<Store>.Filter.Eq(s => s.Id, storeId);

            Store store = await this.storesRepository.GetOneAsync(filter);

            if (store == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorStoreNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "Stores/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            FilterDefinition<Branch> branchesFilter = Builders<Branch>.Filter.Eq(b => b.StoreId, storeId);

            if (ObjectId.TryParse(City, out ObjectId cityId))
            {
                branchesFilter &= Builders<Branch>.Filter.Eq(b => b.CityId, cityId);
            }

            List<BranchViewModel> branches = await storesRepository.GetStoreBranchesAsync(branchesFilter);

            ViewModel = new BranchesViewModel()
            {
                Store = store,
                Branches = branches
            };

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider,
            [FromServices] IBranchesRepository branchesTransactionsRepository)
        {
            var validationContext = new ValidationContext(AddBranchViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId storeId = new ObjectId(AddBranchViewModel.StoreId);

            FilterDefinition<Store> filter = Builders<Store>.Filter.Eq(s => s.Id, storeId);

            bool doesStoreExists = await storesRepository.CountAsync(filter) > 0;

            if (!doesStoreExists)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorStoreNotFound" , localizer["errorStoreNotFound"].Value }
                };

                return new JsonResult(response);
            }

            ObjectId? employeeId = string.IsNullOrWhiteSpace(AddBranchViewModel.EmployeeId) ? null :
                new ObjectId(AddBranchViewModel.EmployeeId);

            if (employeeId != null)
            {
                FilterDefinition<Employee> employeeFilter = Builders<Employee>.Filter.Eq(e => e.Id, employeeId.Value);

                bool doesEmployeeExists = await employeesRepository.CountAsync(employeeFilter) > 0;

                if (!doesEmployeeExists)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(AddBranchViewModel.EmployeeId)  , localizer["errorEmployeeNotFound"].Value }
                };

                    return new JsonResult(response);
                }
            }

            DatabaseOperationResult operationResult = await branchesTransactionsRepository.AddBranchAsync(AddBranchViewModel);

            if (operationResult.Result)
            {
                response.Result = true;

                return new JsonResult(response);
            }
            else
            {
                MongoWriteException ex = operationResult.Error as MongoWriteException;

                string innerException = ex?.InnerException?.ToString() ?? "";
                string errorMessage;

                if (innerException.IndexOf(Branch.ExternalBranchIdUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = "errorDuplicateGrubtechBranchId";
                }
                else
                {
                    errorMessage = "errorDuplicateGrubtechBranchId";
                }

                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { errorMessage , localizer[errorMessage].Value }
                };

                return new JsonResult(response);
            }
        }

        public async Task<JsonResult> OnPostEdit([FromServices] IServiceProvider serviceProvider,
            [FromServices] IDatabaseRepository<Branch> branchesRepository,
            [FromServices] IBranchesRepository branchesTransactionsRepository)
        {
            var validationContext = new ValidationContext(EditBranchViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId storeId = new ObjectId(EditBranchViewModel.StoreId);

            FilterDefinition<Store> storeFilter = Builders<Store>.Filter.Eq(s => s.Id, storeId);

            bool doesStoreExists = await storesRepository.CountAsync(storeFilter) > 0;

            if (!doesStoreExists)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorStoreNotFound" , localizer["errorStoreNotFound"].Value }
                };

                return new JsonResult(response);
            }

            ObjectId? employeeId = string.IsNullOrWhiteSpace(EditBranchViewModel.EmployeeId) ? null :
                new ObjectId(EditBranchViewModel.EmployeeId);

            if (employeeId != null)
            {
                FilterDefinition<Employee> employeeFilter = Builders<Employee>.Filter.Eq(e => e.Id, employeeId.Value);

                bool doesEmployeeExists = await employeesRepository.CountAsync(employeeFilter) > 0;

                if (!doesEmployeeExists)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(EditBranchViewModel.EmployeeId)  , localizer["errorEmployeeNotFound"].Value }
                };

                    return new JsonResult(response);
                }
            }

            ObjectId branchId = new ObjectId(EditBranchViewModel.Id);

            Expression<Func<Branch, bool>> branchFilter = b => b.Id == branchId;

            bool doesBranchExists = await branchesRepository.CountAsync(branchFilter) > 0;

            if (!doesBranchExists)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorBranchNotFound" , localizer["errorBranchNotFound"].Value }
                };

                return new JsonResult(response);
            }

            DatabaseOperationResult operationResult = await branchesTransactionsRepository.UpdateBranchAsync(EditBranchViewModel);

            if (operationResult.Result)
            {
                response.Result = true;

                return new JsonResult(response);
            }
            else
            {
                MongoWriteException ex = operationResult.Error as MongoWriteException;

                string innerException = ex?.InnerException?.ToString() ?? "";
                string errorMessage;

                if (innerException.IndexOf(Branch.ExternalBranchIdUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = "errorDuplicateGrubtechBranchId";
                }
                else
                {
                    errorMessage = "errorDuplicateGrubtechBranchId";
                }

                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { errorMessage , localizer[errorMessage].Value }
                };

                return new JsonResult(response);
            }
        }

        public async Task<IActionResult> OnPostDelete([FromForm] string Id,
            [FromServices] IDatabaseRepository<Branch> branchesRepository,
            [FromServices] IDeletionTransactionalRepository deletionRepository)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorBranchNotFound"],
                TargetArea = "Admins",
                TargetPage = "Stores/Index"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId branchId = new ObjectId(Id);

            FilterDefinition<Branch> filter = Builders<Branch>.Filter.Eq(b => b.Id, branchId);

            Branch branch = await branchesRepository.GetOneAsync(filter);

            if (branch == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            FilterDefinition<BsonDocument> deletionFilter = Builders<BsonDocument>.Filter.Eq("_id", branchId);

            DatabaseOperationResult operationResult = await deletionRepository.DeleteAsync<Branch>(deletionFilter);

            if (operationResult.Result)
            {
                return RedirectToPage("/Stores/Branches", new { area = "Admins", id = branch.StoreId });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }

        public async Task<JsonResult> OnGetEssalyVendors([FromServices] EssalyService essalyService, [FromQuery] string search)
        {
            (bool result, List<EssalyVendor> vendors) vendorSearch = await essalyService.SearchVendor(search);


            return new JsonResult(vendorSearch.vendors);
        }
    }
}
