using Microsoft.AspNetCore.Razor.TagHelpers;
using System.Threading;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.TagHelpers
{
    [HtmlTargetElement("stylesheet", TagStructure = TagStructure.WithoutEndTag)]
    public class StylesheetTagHelper : TagHelper
    {
        public string Area { get; set; }

        public string Name { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            output.TagName = "link";

            string cssFolder = Thread.CurrentThread.CurrentCulture.TextInfo.IsRightToLeft ? "css-rtl" : "css";

            string styleSheetPath = $"/{cssFolder}/{Area}/{Name}.css?nocache={Application.ScriptsVersion}";

            output.Attributes.SetAttribute("href", styleSheetPath);
            output.Attributes.SetAttribute("rel", "stylesheet");
            output.Attributes.SetAttribute("type", "text/css");
        }

        public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
        {
            output.TagName = "link";

            string cssFolder = Thread.CurrentThread.CurrentCulture.TextInfo.IsRightToLeft ? "css-rtl" : "css";

            string styleSheetPath = $"/{cssFolder}/{Area}/{Name}.css?nocache={Application.ScriptsVersion}";

            output.Attributes.SetAttribute("href", styleSheetPath);
            output.Attributes.SetAttribute("rel", "stylesheet");
            output.Attributes.SetAttribute("type", "text/css");

            return Task.CompletedTask;
        }
    }
}
