using Microsoft.AspNetCore.Razor.TagHelpers;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.TagHelpers
{
    [HtmlTargetElement("app-script", TagStructure = TagStructure.NormalOrSelfClosing)]
    public class AppScriptTagHelper : TagHelper
    {
        public string Area { get; set; }

        public string Name { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            output.TagName = "script";

            string scriptPath = $"/js/{Area}/{Name}.js?nocache={Application.ScriptsVersion}";

            output.Attributes.SetAttribute("src", scriptPath);
        }

        public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
        {
            output.TagName = "script";

            string scriptPath = $"/js/{Area}/{Name}.js?nocache={Application.ScriptsVersion}";

            output.Attributes.SetAttribute("src", scriptPath);

            return Task.CompletedTask;
        }
    }
}
