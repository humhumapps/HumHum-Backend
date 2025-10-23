using HumHum.Backend.Models;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace HumHum.Backend.TagHelpers
{
    [HtmlTargetElement("recaptcha")]
    public class GoogleReCaptchaTagHelper : TagHelper
    {
        [ViewContext]
        public ViewContext ViewContext { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            string language = ViewContext.HttpContext.Features.Get<IRequestCultureFeature>()?.RequestCulture.UICulture.TwoLetterISOLanguageName;

            var settings = ViewContext.HttpContext.RequestServices.GetRequiredService<IOptions<GoogleReCaptchaConfiguration>>().Value;

            output.TagMode = TagMode.StartTagAndEndTag;
            output.TagName = null;

            HtmlContentBuilder content = new HtmlContentBuilder();
            content.AppendFormat(@"<div class=""g-recaptcha"" data-sitekey=""{0}""", settings.SiteKey);
            content.AppendFormat("></div>");
            content.AppendLine();
            content.AppendFormat(@"<script src=""https://www.google.com/recaptcha/api.js?hl={0}"" defer></script>", language);

            output.Content.AppendHtml(content);
        }
    }
}
