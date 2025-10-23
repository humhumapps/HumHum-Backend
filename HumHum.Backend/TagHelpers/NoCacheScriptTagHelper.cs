using Microsoft.AspNetCore.Razor.TagHelpers;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.TagHelpers
{
    [HtmlTargetElement("nocache-script", TagStructure = TagStructure.NormalOrSelfClosing)]
    public class NoCacheScriptTagHelper : TagHelper
    {
        public string Src { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            output.TagName = "script";

            string scriptPath = $"{Src}?nocache={Application.ScriptsVersion}";

            output.Attributes.SetAttribute("src", scriptPath);
        }

        public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
        {
            output.TagName = "script";

            string scriptPath = $"{Src}?nocache={Application.ScriptsVersion}";

            output.Attributes.SetAttribute("src", scriptPath);

            return Task.CompletedTask;
        }
    }
}
