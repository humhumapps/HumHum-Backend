using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Companies;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;
using X.PagedList;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Admins.Pages.Companies
{
    public class IndexModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<Company> companiesRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "search")]
        public string Search { get; set; } = "";

        [FromQuery(Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; } = 10;

        [BindProperty]
        public Company ShowCompanyViewModel { get; set; }

        [BindProperty]
        public AddCompanyViewModel AddCompanyViewModel { get; set; }

        [BindProperty]
        public EditCompanyViewModel EditCompanyViewModel { get; set; }

        public PagingViewModel<Company> Companies { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public IndexModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<Company> companiesRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.companiesRepository = companiesRepository;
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

        public async Task<IActionResult> OnGet()
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.CompaniesPermission);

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

            FilterDefinition<Company> companiesFilter;

            if (string.IsNullOrWhiteSpace(Search))
            {
                companiesFilter = Builders<Company>.Filter.Empty;
            }
            else
            {
                companiesFilter = Builders<Company>.Filter.Where(c => c.Name.Contains(Search)
                    || c.ManagerName.Contains(Search) || c.ManagerMobileNumber.Contains(Search)
                    || c.ManagerEmail.Contains(Search) || c.CompanyIban.Contains(Search));
            }

            (long count, IReadOnlyList<Company> documents) results = await companiesRepository
                .GetManyAsync<Company>(CurrentPage, PageSize, companiesFilter, null);

            Companies = new PagingViewModel<Company>()
            {
                Items = results.documents,
                PagedItems = new StaticPagedList<Company>(results.documents, CurrentPage, PageSize, (int)results.count),
                Count = (int)results.count
            };

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(AddCompanyViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId companyId = ObjectId.GenerateNewId();

            var passwordHasher = new PasswordHasher<Company>();

            string hashedPassword = await Task.Run(() => passwordHasher.HashPassword(null, AddCompanyViewModel.ManagerPassword));

            Company company = new Company()
            {
                Name = AddCompanyViewModel.Name,
                AccountType = AddCompanyViewModel.AccountType,
                ManagerName = AddCompanyViewModel.ManagerName,
                ManagerMobileNumber = AddCompanyViewModel.ManagerMobileNumber,
                ManagerEmail = AddCompanyViewModel.ManagerEmail.ToLowerInvariant(),
                ManagerPassword = hashedPassword,
                CompanyIban = AddCompanyViewModel.CompanyIban,
                CommissionPerOrderType = AddCompanyViewModel.CommissionPerOrderType,
                CommissionPerOrder = AddCompanyViewModel.CommissionPerOrder,
                AutomaticCaptainsPayouts = AddCompanyViewModel.AccountType == CompanyAccountType.CaptainsCompany ? AddCompanyViewModel.AutomaticCaptainsPayouts : false
            };

            DatabaseOperationResult operationResult = await companiesRepository.InsertOneAsync(company);

            if (operationResult.Result)
            {
                response.Result = true;

                return new JsonResult(response);
            }
            else
            {
                MongoWriteException ex = operationResult.Error as MongoWriteException;

                string innerException = ex?.InnerException?.ToString() ?? "";

                KeyValuePair<string, string> errorMessage;

                if (innerException.IndexOf(Company.NameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddCompanyViewModel.Name), localizer["errorDuplicateCompanyName"].Value);
                }
                else if (innerException.IndexOf(Company.ManagerMobileNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddCompanyViewModel.ManagerMobileNumber), localizer["errorDuplicateManagerMobileNumber"].Value);
                }
                else if (innerException.IndexOf(Company.ManagerEmailUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddCompanyViewModel.ManagerEmail), localizer["errorDuplicateManagerEmail"].Value);
                }
                else
                {
                    errorMessage = new("errorGeneral", localizer["errorGeneral"].Value);
                }

                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { errorMessage }
                };

                return new JsonResult(response);
            }
        }

        public async Task<JsonResult> OnPostEdit([FromServices] IServiceProvider serviceProvider,
            [FromServices] IStringLocalizer<SharedResource> localizer)
        {
            var validationContext = new ValidationContext(EditCompanyViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId companyId = new ObjectId(EditCompanyViewModel.Id);

            Expression<Func<Company, bool>> filter = c => c.Id == companyId;

            Company company = await companiesRepository.GetOneAsync(filter);

            if (company == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorCompanyNotFound" , localizer["errorCompanyNotFound"].Value }
                };

                return new JsonResult(response);
            }

            var update = Builders<Company>.Update
                .Set(c => c.Name, EditCompanyViewModel.Name)
                .Set(c => c.AccountType, EditCompanyViewModel.AccountType)
                .Set(c => c.ManagerName, EditCompanyViewModel.ManagerName)
                .Set(c => c.ManagerMobileNumber, EditCompanyViewModel.ManagerMobileNumber)
                .Set(c => c.ManagerEmail, EditCompanyViewModel.ManagerEmail)
                .Set(c => c.CompanyIban, EditCompanyViewModel.CompanyIban)
                .Set(c => c.CommissionPerOrderType, EditCompanyViewModel.CommissionPerOrderType)
                .Set(c => c.CommissionPerOrder, EditCompanyViewModel.CommissionPerOrder)
                .Set(c => c.AutomaticCaptainsPayouts, EditCompanyViewModel.AccountType == CompanyAccountType.CaptainsCompany ? EditCompanyViewModel.AutomaticCaptainsPayouts : false);

            if (!string.IsNullOrWhiteSpace(EditCompanyViewModel.ManagerPassword))
            {
                var passwordHasher = new PasswordHasher<Company>();

                string hashedPassword = await Task.Run(() => passwordHasher.HashPassword(company, EditCompanyViewModel.ManagerPassword));

                update = update.Set(c => c.ManagerPassword, hashedPassword);
            }

            DatabaseOperationResult operationResult = await companiesRepository.UpdateOneAsync(filter, update);

            if (operationResult.Result)
            {
                response.Result = true;

                return new JsonResult(response);
            }
            else
            {
                MongoWriteException ex = operationResult.Error as MongoWriteException;

                string innerException = ex?.InnerException?.ToString() ?? "";

                KeyValuePair<string, string> errorMessage;

                if (innerException.IndexOf(Company.NameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditCompanyViewModel.Name), localizer["errorDuplicateCompanyName"].Value);
                }
                else if (innerException.IndexOf(Company.ManagerMobileNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditCompanyViewModel.ManagerMobileNumber), localizer["errorDuplicateManagerMobileNumber"].Value);
                }
                else if (innerException.IndexOf(Company.ManagerEmailUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditCompanyViewModel.ManagerEmail), localizer["errorDuplicateManagerEmail"].Value);
                }
                else
                {
                    errorMessage = new("errorGeneral", localizer["errorGeneral"].Value);
                }

                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { errorMessage }
                };

                return new JsonResult(response);
            }
        }

        public async Task<IActionResult> OnPostDelete([FromForm] string Id,
            [FromServices] IDeletionTransactionalRepository deletionRepository,
            [FromServices] IStringLocalizer<SharedResource> localizer)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorCompanyNotFound"],
                TargetArea = "Admins",
                TargetPage = "Companies/Index"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId companyId = new ObjectId(Id);

            FilterDefinition<Company> filter = Builders<Company>.Filter.Eq(c => c.Id, companyId);

            Company company = await companiesRepository.GetOneAsync(filter);

            if (company == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            FilterDefinition<BsonDocument> deletionFilter = Builders<BsonDocument>.Filter.Eq("_id", companyId);

            FilterDefinition<Captain> captainsFilter = Builders<Captain>.Filter.Eq(c => c.CompanyId, companyId);

            UpdateDefinition<Captain> captainsUpdate = Builders<Captain>.Update.Set(c => c.CompanyId, null);

            DatabaseOperationResult operationResult = await deletionRepository.DeleteThenUpdateAsync<Company, Captain>(deletionFilter, captainsFilter, captainsUpdate);

            if (operationResult.Result)
            {
                return RedirectToPage("/Companies/Index", new { area = "Admins" });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
