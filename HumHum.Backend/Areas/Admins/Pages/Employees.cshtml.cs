using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Employees;
using HumHum.Backend.ViewModels.Admins.Reports;
using HumHum.Backend.ViewModels.Admins.Stores;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using PhoneNumbers;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Admins.Pages
{
    public class EmployeesModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;

        private readonly IStringLocalizer<SharedResource> localizer;

        [BindProperty]
        public AddEmployeeViewModel AddEmployeeViewModel { get; set; }

        [BindProperty]
        public EditEmployeeViewModel EditEmployeeViewModel { get; set; }

        public List<EmployeeDetailsViewModel> Employees { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public EmployeesModel(IDatabaseRepository<Admin> adminsRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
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

        public async Task<IActionResult> OnGet([FromServices] IStoresRepository repository)
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.EmployeesPermission);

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

            Employees = await repository.GetEmployeesWithBranches();

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider,
            [FromServices] IDatabaseRepository<Employee> repository,
            [FromServices] IStringLocalizer<SharedResource> localizer,
            [FromServices] IFilesService filesService, [FromServices] IStorageService storageService)
        {
            var validationContext = new ValidationContext(AddEmployeeViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId employeeId = ObjectId.GenerateNewId();

            var passwordHasher = new PasswordHasher<Employee>();

            string hashedPassword = await Task.Run(() => passwordHasher.HashPassword(null, AddEmployeeViewModel.Password));

            List<EmployeePermission> permissions = AddEmployeeViewModel.AllPermissions
                .Select(p => new EmployeePermission
                {
                    Id = employeeId,
                    Code = p.Key,
                    IsEnabled = p.Value.IsEnabled,
                    ReadAccess = p.Value.IsEnabled && p.Value.ReadAccess,
                    WriteAccess = p.Value.IsEnabled && p.Value.WriteAccess,
                    DeleteAccess = p.Value.IsEnabled && p.Value.DeleteAccess,
                }).ToList();

            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(AddEmployeeViewModel.MobileNumber, "SA");

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            Employee employee = new Employee()
            {
                Username = AddEmployeeViewModel.Username,
                Password = hashedPassword,
                Name = AddEmployeeViewModel.Name,
                MobileNumber = formattedMobileNumber,
                Email = AddEmployeeViewModel.Email,
                Permissions = permissions,
                AccountStatus = AccountStatus.Active,
                EnableNotifications = true,
                VerifiedMobileNumber = true
            };

            if (AddEmployeeViewModel.ProfilePhoto != null)
            {
                string fileName = filesService.CreateFileName(employeeId.ToString(), AddEmployeeViewModel.ProfilePhoto);

                (bool result, string url) imageUploadResult = await storageService.StoreFileAsync(storageService
                    .GetConfiguration().EmployeesContainer, fileName, AddEmployeeViewModel.ProfilePhoto);

                if (!imageUploadResult.result)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(AddEmployeeViewModel.ProfilePhoto) , localizer["errorUploadEmployeePhoto"].Value }
                };

                    return new JsonResult(response);
                }

                employee.ProfilePhoto = imageUploadResult.url;
            }

            DatabaseOperationResult operationResult = await repository.InsertOneAsync(employee);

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

                if (innerException.IndexOf(Employee.UsernameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddEmployeeViewModel.Username), localizer["errorDuplicateEmployeeUsername"].Value);
                }
                else if (innerException.IndexOf(Employee.MobileNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddEmployeeViewModel.MobileNumber), localizer["errorDuplicateEmployeeMobileNumber"].Value);
                }
                else if (innerException.IndexOf(Employee.EmailUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddEmployeeViewModel.Email), localizer["errorDuplicateEmployeeEmail"].Value);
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
            [FromServices] IDatabaseRepository<Employee> repository,
            [FromServices] IStringLocalizer<SharedResource> localizer,
            [FromServices] IFilesService filesService, [FromServices] IStorageService storageService)
        {
            var validationContext = new ValidationContext(EditEmployeeViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId employeeId = new ObjectId(EditEmployeeViewModel.Id);

            Expression<Func<Employee, bool>> filter = e => e.Id == employeeId;

            Employee employee = await repository.GetOneAsync(filter);

            if (employee == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorEmployeeNotFound" , localizer["errorEmployeeNotFound"].Value }
                };

                return new JsonResult(response);
            }

            List<EmployeePermission> permissions = EditEmployeeViewModel.AllPermissions
                .Select(p => new EmployeePermission
                {
                    Id = ObjectId.GenerateNewId(),
                    Code = p.Key,
                    IsEnabled = p.Value.IsEnabled,
                    ReadAccess = p.Value.IsEnabled && p.Value.ReadAccess,
                    WriteAccess = p.Value.IsEnabled && p.Value.WriteAccess,
                    DeleteAccess = p.Value.IsEnabled && p.Value.DeleteAccess,
                }).ToList();

            PhoneNumberUtil phoneNumberUtil = PhoneNumberUtil.GetInstance();

            PhoneNumber mobileNumber = phoneNumberUtil.Parse(EditEmployeeViewModel.MobileNumber, "SA");

            string formattedMobileNumber = phoneNumberUtil.Format(mobileNumber, PhoneNumberFormat.E164);

            var update = Builders<Employee>.Update
                .Set(e => e.Username, EditEmployeeViewModel.Username)
                .Set(e => e.Name, EditEmployeeViewModel.Name)
                .Set(e => e.MobileNumber, formattedMobileNumber)
                .Set(e => e.Permissions, permissions)
                .Set(e => e.ProfilePhoto, EditEmployeeViewModel.ProfilePhotoUrl)
                .Set(e => e.Email, EditEmployeeViewModel.Email)
                .Set(e => e.VerifiedMobileNumber, true);

            if (!string.IsNullOrWhiteSpace(EditEmployeeViewModel.Password))
            {
                var passwordHasher = new PasswordHasher<Employee>();

                string hashedPassword = await Task.Run(() => passwordHasher.HashPassword(employee, EditEmployeeViewModel.Password));

                update = update.Set(e => e.Password, hashedPassword);
            }

            if (EditEmployeeViewModel.ProfilePhoto != null)
            {
                string fileName = filesService.CreateFileName(id: EditEmployeeViewModel.Id, file: EditEmployeeViewModel.ProfilePhoto);

                var storeUserPhoto = await storageService.StoreFileAsync(containerName: storageService.GetConfiguration().EmployeesContainer,
                    fileName: fileName, EditEmployeeViewModel.ProfilePhoto);

                if (storeUserPhoto.result)
                {
                    update = update.Set(e => e.ProfilePhoto, storeUserPhoto.url);
                }
            }

            DatabaseOperationResult operationResult = await repository.UpdateOneAsync(filter, update);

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

                if (innerException.IndexOf(Employee.UsernameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditEmployeeViewModel.Username), localizer["errorDuplicateEmployeeUsername"].Value);
                }
                else if (innerException.IndexOf(Employee.MobileNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditEmployeeViewModel.MobileNumber), localizer["errorDuplicateEmployeeMobileNumber"].Value);
                }
                else if (innerException.IndexOf(Employee.EmailUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditEmployeeViewModel.Email), localizer["errorDuplicateEmployeeEmail"].Value);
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

        public async Task<IActionResult> OnGetExportEmployees([FromServices] IReportsService reportsService)
        {
            ReportResultViewModel report = await reportsService.GetEmployeesReport();

            if (report.File.Position != 0)
            {
                report.File.Seek(0, SeekOrigin.Begin);
            }

            return File(report.File, Formats.ExcelSheetMimeType, report.FileName);
        }

        public async Task<IActionResult> OnPostDelete([FromForm] string Id,
            [FromServices] IDatabaseRepository<Employee> repository,
            [FromServices] IDeletionTransactionalRepository deletionRepository,
            [FromServices] IStringLocalizer<SharedResource> localizer, [FromServices] IStorageService storageService)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorEmployeeNotFound"],
                TargetArea = "Admins",
                TargetPage = "Employees"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId employeeId = new ObjectId(Id);

            FilterDefinition<Employee> filter = Builders<Employee>.Filter.Eq(e => e.Id, employeeId);

            Employee employee = await repository.GetOneAsync(filter);

            if (employee == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            FilterDefinition<BsonDocument> deletionFilter = Builders<BsonDocument>.Filter.Eq("_id", employeeId);

            FilterDefinition<Branch> branchesFilter = Builders<Branch>.Filter.Eq(b => b.EmployeeId, employeeId);

            UpdateDefinition<Branch> branchesUpdate = Builders<Branch>.Update.Set(b => b.EmployeeId, null);

            DatabaseOperationResult operationResult = await deletionRepository.DeleteThenUpdateAsync<Employee, Branch>(deletionFilter, branchesFilter, branchesUpdate);

            if (operationResult.Result)
            {
                string fileName = employee.ProfilePhoto.Split("/").Last();

                await storageService.DeleteFileAsync(storageService
                                    .GetConfiguration().EmployeesContainer, fileName);

                return RedirectToPage("/Employees", new { area = "Admins" });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
