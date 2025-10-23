using HumHum.Backend.ApiModels;
using HumHum.Backend.Misc;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HumHum.Backend.Filters
{
    public class ModelFilter : ActionFilterAttribute
    {
        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (context.ModelState.IsValid)
            {
                await next();
            }
            else
            {
                List<string> errors = context.ModelState.Where(y => y.Value?.Errors?.Count > 0)
                           .SelectMany(x => x.Value.Errors)
                           .Select(x => x.ErrorMessage)
                           .ToList();

                ApiResponse apiResponse = new ApiResponse() { Error = true, Code = ApiCodes.IncorrectParameters, Messages = errors };
                context.Result = new JsonResult(value: apiResponse);
            }
        }
    }
}
