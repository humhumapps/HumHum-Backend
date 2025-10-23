using HumHum.Backend.Resources;
using HumHum.Backend.Services;
using HumHum.Backend.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HumHum.Backend.Filters
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = false)]
    public class ValidateGoogleReCaptchaAttribute : Attribute, IAsyncPageFilter
    {
        public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context)
        {
            return Task.CompletedTask;
        }

        public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
        {
            if (SkipValidation(context.HttpContext))
            {
                await next();

                return;
            }

            IServiceProvider serviceProvider = context.HttpContext.RequestServices;

            GoogleReCaptchaService reCaptchaService = serviceProvider.GetService<GoogleReCaptchaService>();

            bool didGetValue = context.HttpContext.Request.Form.TryGetValue("g-recaptcha-response", out var reCaptchaResponse);

            if (!didGetValue || reCaptchaResponse.Count < 1 || string.IsNullOrWhiteSpace(reCaptchaResponse[0]))
            {
                IStringLocalizer<SharedResource> localizer = serviceProvider.GetService<IStringLocalizer<SharedResource>>();

                ContentResponse response = new ContentResponse()
                {
                    Result = false,
                    Errors = new Dictionary<string, string>
                    {
                        { "g-recaptcha-response" , localizer["errorRequiredField"].Value }
                    }
                };

                context.Result = new JsonResult(response);

                return;
            }

            bool isValid = await reCaptchaService.IsValidAsync(reCaptchaResponse);

            if (!isValid)
            {
                IStringLocalizer<SharedResource> localizer = serviceProvider.GetService<IStringLocalizer<SharedResource>>();

                ContentResponse response = new ContentResponse()
                {
                    Result = false,
                    Errors = new Dictionary<string, string>
                    {
                        { "g-recaptcha-response" , localizer["errorGoogleReCaptcha"].Value }
                    }
                };

                context.Result = new JsonResult(response);

                return;
            }

            await next();
        }

        private static bool SkipValidation(HttpContext context)
        {
            return HttpMethods.IsGet(context.Request.Method)
                 || HttpMethods.IsHead(context.Request.Method)
                 || HttpMethods.IsOptions(context.Request.Method)
                 || !context.Request.HasFormContentType;
        }
    }
}
