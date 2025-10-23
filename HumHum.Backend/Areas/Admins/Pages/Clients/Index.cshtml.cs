using Ganss.Excel;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Clients;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Shared.Clients;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;
using X.PagedList;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Admins.Pages.Clients
{
    public class IndexModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IDatabaseRepository<Client> repository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "search")]
        public string Search { get; set; } = "";

        [FromQuery(Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; } = 10;

        [BindProperty]
        public EditClientViewModel EditClientViewModel { get; set; }

        public PagingViewModel<Client> ViewModel { get; set; }

        public IDictionary<RedisKey, RedisValue> VerificationCodes { get; set; } = new Dictionary<RedisKey, RedisValue>();

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public IndexModel(IDatabaseRepository<Admin> adminsRepository,
            IDatabaseRepository<Client> repository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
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

        public async Task<IActionResult> OnGet([FromServices] IRedisStorageRepository redis)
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

            Expression<Func<Client, bool>> clientsFilter;

            if (string.IsNullOrWhiteSpace(Search))
            {
                clientsFilter = c => true;
            }
            else
            {
                clientsFilter = c => c.Name.Contains(Search) || c.MobileNumber.Contains(Search)
                    || c.Email.Contains(Search);
            }

            ProjectionDefinition<Client, Client> projection = Builders<Client>
                .Projection
                .Exclude(c => c.Password)
                .Exclude(c => c.Token);

            (long count, IReadOnlyList<Client> documents) results = await repository
                .GetManyAsync(CurrentPage, PageSize, clientsFilter, projection);

            ViewModel = new PagingViewModel<Client>()
            {
                Items = results.documents,
                PagedItems = new StaticPagedList<Client>(results.documents, CurrentPage,
                PageSize, (int)results.count),
                Count = (int)results.count
            };

            RedisKey[] verificationCodesKeys = ViewModel.Items.Select(c =>
            {
                string verificationCodeKey = string.Format(CultureInfo.InvariantCulture, "{0}_{1}_verification_code", "client", c.MobileNumber);

                return new RedisKey(verificationCodeKey);
            }).ToArray();

            VerificationCodes = await redis.GetRedisValuesAsync(verificationCodesKeys);

            return Page();
        }


        public async Task<IActionResult> OnGetExport([FromServices] IDatabaseRepository<Client> clientsRepository)
        {
            FilterDefinition<Client> filter = Builders<Client>.Filter.Empty;

            ProjectionDefinition<Client, ClientExportItem> projection = Builders<Client>.Projection.As<ClientExportItem>();

            List<ClientExportItem> clients = await clientsRepository.GetManyAsAsync(filter, projection);

            string fileName = string.Format(CultureInfo.InvariantCulture, "clients-{0}.xlsx", DateTime.Now.ToString(Formats.Date));

            ExcelMapper excelMapper = new ExcelMapper();
            excelMapper.AddMapping<ClientExportItem>("Gender", c => c.Gender)
                .SetCellUsing((cell, genderObject) =>
                {
                    Gender gender = (Gender)genderObject;

                    string genderText = localizer[gender == Gender.Male ? "male" : "female"];

                    cell.SetCellValue(genderText);
                });

            MemoryStream stream = new MemoryStream();

            await excelMapper.SaveAsync(stream, clients);

            return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        public async Task<JsonResult> OnPost([FromServices] IServiceProvider serviceProvider,
            [FromServices] IStringLocalizer<SharedResource> localizer, [FromServices] IFilesService filesService,
            [FromServices] IStorageService storageService)
        {
            var validationContext = new ValidationContext(EditClientViewModel, serviceProvider, null);

            ContentResponse response = new ContentResponse();

            LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

            if (!validationResult.Result)
            {
                response.Result = false;
                response.Errors = validationResult.Errors;

                return new JsonResult(response);
            }

            ObjectId clientId = new ObjectId(EditClientViewModel.Id);

            Expression<Func<Client, bool>> filter = c => c.Id == clientId;

            Client client = await repository.GetOneAsync(filter);

            if (client == null)
            {
                response.Result = false;
                response.Errors = new Dictionary<string, string> {
                    { "errorClientNotFound" , localizer["errorClientNotFound"].Value }
                };

                return new JsonResult(response);
            }

            var update = Builders<Client>.Update
                .Set(c => c.AccountStatus, EditClientViewModel.AccountStatus)
                .Set(c => c.Name, EditClientViewModel.Name)
                .Set(c => c.Gender, EditClientViewModel.Gender)
                .Set(c => c.MobileNumber, EditClientViewModel.MobileNumber)
                .Set(c => c.Email, EditClientViewModel.Email);


            if (!string.IsNullOrWhiteSpace(EditClientViewModel.Password))
            {
                var passwordHasher = new PasswordHasher<Client>();

                string hashedPassword = await Task.Run(() => passwordHasher.HashPassword(client, EditClientViewModel.Password));

                update = update.Set(c => c.Password, hashedPassword);
            }

            if (EditClientViewModel.ProfilePhoto != null)
            {
                string fileName = filesService.CreateFileName(clientId.ToString(), EditClientViewModel.ProfilePhoto);

                (bool result, string url) imageUploadResult = await storageService.StoreFileAsync(storageService
                    .GetConfiguration().ClientsContainer, fileName, EditClientViewModel.ProfilePhoto, true);

                if (!imageUploadResult.result)
                {
                    response.Result = false;
                    response.Errors = new Dictionary<string, string> {
                    { nameof(EditClientViewModel.ProfilePhoto) , localizer["errorUploadProfilePhoto"].Value }
                };

                    return new JsonResult(response);
                }

                update = update.Set(c => c.ProfilePhoto, imageUploadResult.url);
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

                if (innerException.IndexOf(Client.MobileNumberUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditClientViewModel.MobileNumber), localizer["errorDuplicateClientMobileNumber"].Value);
                }
                else if (innerException.IndexOf(Client.EmailUniqueIndex, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = new(nameof(EditClientViewModel.Email), localizer["errorDuplicateClientEmail"].Value);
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
    }
}
