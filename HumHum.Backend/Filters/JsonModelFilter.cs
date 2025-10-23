using HumHum.Backend.ApiModels;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace HumHum.Backend.Filters
{
    public class JsonModelFilter : ActionFilterAttribute
    {
        private readonly Type modelType;
        private readonly bool validateFiles;
        private string[] filesNames;

        public JsonModelFilter(Type modelType, bool validateFiles, string[] filesNames)
        {
            this.modelType = modelType;
            this.validateFiles = validateFiles;
            this.filesNames = filesNames;
        }

        public override async Task OnActionExecutionAsync(ActionExecutingContext context,
            ActionExecutionDelegate next)
        {
            IFormCollection form = await context.HttpContext.Request.ReadFormAsync();

            try
            {
                if (form == null || form.Count == 0 || !form.ContainsKey(Const.Parameters.Model))
                {
                    finishWithError(context: context);
                    return;
                }

                string data = form[Const.Parameters.Model];

                object model = JsonConvert.DeserializeObject(value: data, modelType, settings: Const.SerializerSettings);

                IServiceProvider serviceProvider = context.HttpContext.RequestServices.GetRequiredService<IServiceProvider>();

                var results = new List<ValidationResult>();
                var validationContext = new ValidationContext(model, serviceProvider, null);

                LocalizedValidationResult validationResult = ValidationUtils.TryValidateObject(validationContext);

                if (model == null || !validationResult.Result)
                {
                    ApiResponse apiResponse = new ApiResponse()
                    {
                        Error = true,
                        Code = ApiCodes.IncorrectParameters,
                        Messages = validationResult.Errors.Values.ToList()
                    };

                    context.Result = new JsonResult(value: apiResponse);

                    return;
                }

                if (validateFiles && filesNames?.Any() == true)
                {
                    bool allFilesExists = filesNames.All(fileName => form?.Files?
                        .Any(formFile => formFile?.Name == fileName) == true);

                    if (!allFilesExists)
                    {
                        IStringLocalizer<SharedResource> localizer = serviceProvider
                            .GetService<IStringLocalizer<SharedResource>>();

                        ApiResponse apiResponse = new ApiResponse()
                        {
                            Error = true,
                            Code = ApiCodes.IncorrectParameters,
                            Messages = new() { localizer["errorRequiredFiles"] }
                        };

                        context.Result = new JsonResult(value: apiResponse);
                        return;
                    }
                }

                context.ActionArguments[Const.Parameters.Model] = model;

                await next();
            }
            catch
            {
                finishWithError(context: context);
            }

            finishWithError(context: context);
        }

        private void finishWithError(ActionExecutingContext context)
        {
            var localizer = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();

            ApiResponse apiResponse = new ApiResponse()
            {
                Error = true,
                Code = ApiCodes.IncorrectParameters,
                Messages = new List<string>() { localizer["errorInvalidInput"] }
            };

            context.Result = new JsonResult(value: apiResponse);
        }
    }
}
