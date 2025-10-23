using Microsoft.AspNetCore.Razor.TagHelpers;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.TagHelpers
{
    [HtmlTargetElement("nocache-stylesheet", TagStructure = TagStructure.WithoutEndTag)]
    public class NoCacheStylesheetTagHelper : TagHelper
    {
        public string Href { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            output.TagName = "link";

            string styleSheetPath = $"{Href}?nocache={Application.ScriptsVersion}";

            output.Attributes.SetAttribute("href", styleSheetPath);
            output.Attributes.SetAttribute("rel", "stylesheet");
            output.Attributes.SetAttribute("type", "text/css");
        }

        public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
        {
            output.TagName = "link";

            string styleSheetPath = $"{Href}?nocache={Application.ScriptsVersion}";

            output.Attributes.SetAttribute("href", styleSheetPath);
            output.Attributes.SetAttribute("rel", "stylesheet");
            output.Attributes.SetAttribute("type", "text/css");

            return Task.CompletedTask;
        }
    }
}
