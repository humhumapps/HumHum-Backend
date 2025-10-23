using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Captains;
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
using System.Security.Claims;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages.Captains
{
    public class VehiclesBrandsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<VehicleBrand> vehiclesBrandsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [BindProperty]
        public AddVehicleBrandViewModel AddVehicleBrandViewModel { get; set; }

        [BindProperty]
        public EditVehicleBrandViewModel EditVehicleBrandViewModel { get; set; }

        public List<VehicleBrand> ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public VehiclesBrandsModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<VehicleBrand> vehiclesBrandsRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.vehiclesBrandsRepository = vehiclesBrandsRepository;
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

            bool? isAuthorized = Admin?.IsAuthorized(Admin.VehiclesBrandsPermission);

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

            ViewModel = await vehiclesBrandsRepository.GetAllAsync();

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(AddVehicleBrandViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            VehicleBrand vehicleBrand = new VehicleBrand()
            {
                Name = AddVehicleBrandViewModel.Name,
                Models = new List<VehicleModel>()
            };

            DatabaseOperationResult operationResult = await vehiclesBrandsRepository.InsertOneAsync(vehicleBrand);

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

                if (innerException.IndexOf(VehicleBrand.NameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(AddVehicleBrandViewModel.Name), localizer["errorDuplicateVehicleBrandName"].Value);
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

        public async Task<JsonResult> OnPostEdit([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(EditVehicleBrandViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId VehicleBrandId = new ObjectId(EditVehicleBrandViewModel.Id);

            FilterDefinition<VehicleBrand> filter = Builders<VehicleBrand>.Filter.Eq(vb => vb.Id, VehicleBrandId);

            VehicleBrand vehicleBrand = await vehiclesBrandsRepository.GetOneAsync(filter);

            if (vehicleBrand == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorVehicleBrandNotFound" , localizer["errorVehicleBrandNotFound"].Value }
                };

                return new JsonResult(response);
            }

            UpdateDefinition<VehicleBrand> update = Builders<VehicleBrand>.Update
                .Set(vb => vb.Name, EditVehicleBrandViewModel.Name);

            DatabaseOperationResult operationResult = await vehiclesBrandsRepository.UpdateOneAsync(filter, update);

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

                if (innerException.IndexOf(VehicleBrand.NameUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditVehicleBrandViewModel.Name), localizer["errorDuplicateVehicleBrandName"].Value);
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
            [FromServices] IDeletionTransactionalRepository deletionRepository)
        {
            MessageViewModel messageModel = new MessageViewModel()
            {
                Result = false,
                Message = localizer["errorVehicleBrandNotFound"],
                TargetArea = "Admins",
                TargetPage = "Captains/VehiclesBrands"
            };

            if (string.IsNullOrWhiteSpace(Id))
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }

            ObjectId vehicleBrandId = new ObjectId(Id);

            FilterDefinition<VehicleBrand> filter = Builders<VehicleBrand>.Filter.Eq(vb => vb.Id, vehicleBrandId);

            VehicleBrand vehiclesBrands = await vehiclesBrandsRepository.GetOneAsync(filter);

            if (vehiclesBrands == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            FilterDefinition<BsonDocument> deletionFilter = Builders<BsonDocument>.Filter.Eq("_id", vehicleBrandId);

            FilterDefinition<Captain> captainsFilter = Builders<Captain>.Filter.Eq(c => c.VehicleBrandData.BrandId, vehicleBrandId);

            UpdateDefinition<Captain> captainsUpdate = Builders<Captain>.Update.Set(c => c.VehicleBrandData, null);

            DatabaseOperationResult operationResult = await deletionRepository.DeleteThenUpdateAsync<VehicleBrand, Captain>(deletionFilter, captainsFilter, captainsUpdate);

            if (operationResult.Result)
            {
                return RedirectToPage("/Captains/VehiclesBrands", new { area = "Admins" });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
