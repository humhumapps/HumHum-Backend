using HumHum.Backend.DataModels;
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
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages.Captains
{
    public class VehicleModelsModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<VehicleBrand> vehiclesBrandsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "id")]
        public string Id { get; set; } = "";

        [BindProperty]
        public VehicleBrand ShowViewModel { get; set; }

        [BindProperty]
        public AddVehicleModelViewModel AddVehicleModelViewModel { get; set; }

        [BindProperty]
        public EditVehicleModelViewModel EditVehicleModelViewModel { get; set; }

        public VehicleBrand ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public VehicleModelsModel(IDatabaseRepository<Admin> adminsRepository,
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

            ObjectId vehicleBrandId = new ObjectId(Id);

            FilterDefinition<VehicleBrand> filter = Builders<VehicleBrand>.Filter.Eq(s => s.Id, vehicleBrandId);

            ViewModel = await vehiclesBrandsRepository.GetOneAsync(filter);

            if (ViewModel == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorVehicleBrandNotFound"],
                    TargetArea = "Admins",
                    TargetPage = "Captains/VehiclesBrands"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            return Page();
        }

        public async Task<JsonResult> OnPostAdd([FromServices] IServiceProvider serviceProvider)
        {
            var validationContext = new ValidationContext(AddVehicleModelViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId vehicleBrandId = new ObjectId(AddVehicleModelViewModel.VehicleBrandId);

            FilterDefinition<VehicleBrand> filter = Builders<VehicleBrand>.Filter.Eq(s => s.Id, vehicleBrandId);

            VehicleBrand vehicleBrand = await vehiclesBrandsRepository.GetOneAsync(filter);

            if (vehicleBrand == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorVehicleBrandNotFound" , localizer["errorVehicleBrandNotFound"].Value }
                };

                return new JsonResult(response);
            }

            bool hasDuplicateName = vehicleBrand.Models.Any(vm => vm.Name == AddVehicleModelViewModel.Name);

            if (hasDuplicateName)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { nameof(AddVehicleModelViewModel.Name) , localizer["errorDuplicateVehicleModelName"].Value }
                };

                return new JsonResult(response);
            }

            VehicleModel vehicleModel = new VehicleModel()
            {
                Id = ObjectId.GenerateNewId(),
                Name = AddVehicleModelViewModel.Name,
            };

            UpdateDefinition<VehicleBrand> update = Builders<VehicleBrand>.Update.Push(vb => vb.Models, vehicleModel);

            DatabaseOperationResult operationResult = await vehiclesBrandsRepository.UpdateOneAsync(filter, update);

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
            var validationContext = new ValidationContext(EditVehicleModelViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId vehicleBrandId = new ObjectId(EditVehicleModelViewModel.VehicleBrandId);

            FilterDefinition<VehicleBrand> filter = Builders<VehicleBrand>.Filter.Eq(vb => vb.Id, vehicleBrandId);

            VehicleBrand vehicleBrand = await vehiclesBrandsRepository.GetOneAsync(filter);

            if (vehicleBrand == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorVehicleBrandNotFound" , localizer["errorVehicleBrandNotFound"].Value }
                };

                return new JsonResult(response);
            }

            bool hasDuplicateName = vehicleBrand.Models.Any(vm => vm.Name == EditVehicleModelViewModel.Name);

            if (hasDuplicateName)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { nameof(EditVehicleModelViewModel.Name) , localizer["errorDuplicateVehicleModelName"].Value }
                };

                return new JsonResult(response);
            }

            ObjectId vehicleModelId = new ObjectId(EditVehicleModelViewModel.Id);

            VehicleModel vehicleModel = vehicleBrand.Models.FirstOrDefault(vm => vm.Id == vehicleModelId);

            if (vehicleModel == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorVehicleModelNotFound" , localizer["errorVehicleModelNotFound"].Value }
                };

                return new JsonResult(response);
            }

            vehicleModel = new VehicleModel()
            {
                Id = vehicleModelId,
                Name = EditVehicleModelViewModel.Name
            };

            filter &= Builders<VehicleBrand>.Filter.Where(vb => vb.Models.Any(p => p.Id == vehicleModelId));

            UpdateDefinition<VehicleBrand> update = Builders<VehicleBrand>.Update
                .Set(vb => vb.Models[-1], vehicleModel);

            DatabaseOperationResult operationResult = await vehiclesBrandsRepository.UpdateOneAsync(filter, update);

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
            [FromForm] string VehicleBrandId,
            [FromServices] ICaptainsAccountsService captainsAccountsService)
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

            ObjectId vehicleBrandObjectId = new ObjectId(VehicleBrandId);

            ObjectId vehicleModelId = new ObjectId(Id);

            FilterDefinition<VehicleBrand> filter = Builders<VehicleBrand>.Filter
                .Where(vb => vb.Id == vehicleBrandObjectId);

            VehicleBrand vehicleBrand = await vehiclesBrandsRepository.GetOneAsync(filter);

            if (vehicleBrand == null)
            {
                messageModel.Message = localizer["errorVehicleBrandNotFound"];

                return RedirectToPage("/Message", messageModel);
            }

            VehicleModel vehicleModel = vehicleBrand.Models.FirstOrDefault(vm => vm.Id == vehicleModelId);

            if (vehicleModel == null)
            {
                return RedirectToPage("/Message", messageModel);
            }

            DatabaseOperationResult operationResult = await captainsAccountsService.DeleteVehiclesModel(vehicleBrandObjectId, vehicleModelId);

            if (operationResult.Result)
            {
                return RedirectToPage("/Captains/VehiclesModels", new { area = "Admins", id = VehicleBrandId });
            }
            else
            {
                return RedirectToPage("/Message", routeValues: messageModel);
            }
        }
    }
}
