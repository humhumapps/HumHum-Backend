using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins;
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
using System.Linq;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages
{
    public class AdminsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> repository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [BindProperty]
        public AddAdminViewModel AddAdminViewModel { get; set; }

        [BindProperty]
        public EditAdminViewModel EditAdminViewModel { get; set; }

        public List<Admin> Admins { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public AdminsModel(IDatabaseRepository<Admin> repository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.repository = repository;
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

            Admin = await repository.GetOneAsync(adminFilter);

            bool isAuthorized = Admin.AccountType == AdminAccountType.SystemManager;

            if (!isAuthorized)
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

            Admins = await repository.GetAllAsync();

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider,
            [FromServices] IFilesService filesService, [FromServices] IStorageService storageService)
        {
            var validationContext = new ValidationContext(AddAdminViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId adminId = ObjectId.GenerateNewId();

            var passwordHasher = new PasswordHasher<Admin>();

            string hashedPassword = await Task.Run(() => passwordHasher.HashPassword(null, AddAdminViewModel.Password));

            List<AdminPermission> permissions = AddAdminViewModel.AllPermissions
                .Select(p => new AdminPermission
                {
                    Id = adminId,
                    Code = p.Key,
                    IsEnabled = p.Value.IsEnabled,
                    ReadAccess = p.Value.IsEnabled && p.Value.ReadAccess,
                    AddAccess = p.Value.IsEnabled && p.Value.AddAccess,
                    WriteAccess = p.Value.IsEnabled && p.Value.WriteAccess,
                    DeleteAccess = p.Value.IsEnabled && p.Value.DeleteAccess,
                }).ToList();

            Admin admin = new Admin()
            {
                Id = adminId,
                Password = hashedPassword,
                Name = AddAdminViewModel.Name,
                MobileNumber = AddAdminViewModel.MobileNumber,
                Email = AddAdminViewModel.Email.ToLowerInvariant(),
                AccountType = AddAdminViewModel.AccountType,
                Permissions = permissions
            };

            if (AddAdminViewModel.ProfilePhoto != null)
            {
                string fileName = filesService.CreateFileName(adminId.ToString(), AddAdminViewModel.ProfilePhoto);

                (bool result, string url) imageUploadResult = await storageService.StoreFileAsync(storageService
                    .GetConfiguration().AdminsContainer, fileName, AddAdminViewModel.ProfilePhoto);

                if (!imageUploadResult.result)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(AddAdminViewModel.ProfilePhoto) , localizer["errorUploadAdminPhoto"].Value }
                };

                    return new JsonResult(response);
                }

                admin.ProfilePhoto = imageUploadResult.url;
            }

            DatabaseOperationResult operationResult = await repository.InsertOneAsync(admin);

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

                if (innerException.IndexOf(Admin.MobileNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddAdminViewModel.MobileNumber), localizer["errorDuplicateAdminMobileNumber"].Value);
                }
                else if (innerException.IndexOf(Admin.EmailUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddAdminViewModel.Email), localizer["errorDuplicateAdminEmail"].Value);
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
            [FromServices] IFilesService filesService, [FromServices] IStorageService storageService)
        {
            var validationContext = new ValidationContext(EditAdminViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId adminId = new ObjectId(EditAdminViewModel.Id);

            Expression<Func<Admin, bool>> filter = a => a.Id == adminId;

            Admin admin = await repository.GetOneAsync(filter);

            if (admin == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorAdminNotFound" , localizer["errorAdminNotFound"].Value }
                };

                return new JsonResult(response);
            }

            List<AdminPermission> permissions = EditAdminViewModel.AllPermissions
                .Select(p => new AdminPermission
                {
                    Id = ObjectId.GenerateNewId(),
                    Code = p.Key,
                    IsEnabled = p.Value.IsEnabled,
                    ReadAccess = p.Value.IsEnabled && p.Value.ReadAccess,
                    AddAccess = p.Value.IsEnabled && p.Value.AddAccess,
                    WriteAccess = p.Value.IsEnabled && p.Value.WriteAccess,
                    DeleteAccess = p.Value.IsEnabled && p.Value.DeleteAccess,
                }).ToList();

            var update = Builders<Admin>.Update
                .Set(a => a.Name, EditAdminViewModel.Name)
                .Set(a => a.MobileNumber, EditAdminViewModel.MobileNumber)
                .Set(a => a.AccountType, EditAdminViewModel.AccountType)
                .Set(a => a.Permissions, permissions)
                .Set(a => a.ProfilePhoto, EditAdminViewModel.ProfilePhotoUrl)
                .Set(a => a.Email, EditAdminViewModel.Email.ToLowerInvariant());

            if (!string.IsNullOrWhiteSpace(EditAdminViewModel.Password))
            {
                var passwordHasher = new PasswordHasher<Admin>();

                string hashedPassword = await Task.Run(() => passwordHasher.HashPassword(Admin, EditAdminViewModel.Password));

                update = update.Set(a => a.Password, hashedPassword);
            }

            if (EditAdminViewModel.ProfilePhoto != null)
            {
                string fileName = filesService.CreateFileName(id: EditAdminViewModel.Id, file: EditAdminViewModel.ProfilePhoto);

                var storeUserPhoto = await storageService.StoreFileAsync(containerName: storageService.GetConfiguration().AdminsContainer,
                    fileName: fileName, EditAdminViewModel.ProfilePhoto);

                if (storeUserPhoto.result)
                {
                    update = update.Set(a => a.ProfilePhoto, storeUserPhoto.url);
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

                if (innerException.IndexOf(Admin.MobileNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditAdminViewModel.MobileNumber), localizer["errorDuplicateAdminMobileNumber"].Value);
                }
                else if (innerException.IndexOf(Admin.EmailUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditAdminViewModel.Email), localizer["errorDuplicateAdminEmail"].Value);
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
            [FromServices] IStorageService storageService)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorAdminNotFound"],
                TargetArea = "Admins",
                TargetPage = "Admins"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            FilterDefinition<Admin> filter = Builders<Admin>.Filter.Empty;

            long count = await repository.CountAsync(filter);

            if (count <= 1)
            {
                messageModel.Message = localizer["errorOneAdmin"];

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId adminId = new ObjectId(Id);

            filter = Builders<Admin>.Filter.Eq(a => a.Id, adminId);

            Admin admin = await repository.GetOneAsync(filter);

            if (admin == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            FilterDefinition<BsonDocument> deleteionFilter = Builders<BsonDocument>.Filter.Eq("_id", adminId);

            DatabaseOperationResult operationResult = await deletionRepository.DeleteAsync<Admin>(deleteionFilter);

            if (operationResult.Result)
            {
                string fileName = admin.ProfilePhoto.Split("/").Last();

                await storageService.DeleteFileAsync(storageService
                                    .GetConfiguration().AdminsContainer, fileName);

                return RedirectToPage("/Admins", new { area = "Admins" });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
