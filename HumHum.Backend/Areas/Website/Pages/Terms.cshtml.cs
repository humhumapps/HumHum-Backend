using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.ViewModels.Admins;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Website.Pages
{
    public class TermsModel : PageModel
    {
        private readonly IRedisStorageRepository settingsRepository;

        public string TermsAndConditions { get; set; }

        public TermsModel(IRedisStorageRepository settingsRepository)
        {
            this.settingsRepository = settingsRepository;
        }

        public async Task<IActionResult> OnGet()
        {
            string key = this.IsRightToLeft() ? nameof(SettingsViewModel.ArabicTermsAndConditions)
                : nameof(SettingsViewModel.EnglishTermsAndConditions);

            TermsAndConditions = await settingsRepository.GetRedisValueAsync(key, "");

            return Page();
        }
    }
}
