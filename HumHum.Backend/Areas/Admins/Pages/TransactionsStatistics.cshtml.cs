using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.ViewModels.Admins;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MongoDB.Bson;
using System.Security.Claims;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.Admins.Pages
{
    public class TransactionsStatisticsModel : PageModel
    {
        private readonly IComplexQueriesRepository complexRepository;

        public TransactionsStatisticsViewModel ViewModel { get; set; }

        public Admin Admin { get; set; }

        public TransactionsStatisticsModel(IComplexQueriesRepository complexRepository, IHttpContextAccessor httpContext)
        {
            this.complexRepository = complexRepository;

            var claims = httpContext.HttpContext.User;

            Admin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Const.Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Const.Parameters.PhotoUrl).Value,
            };
        }

        public async Task<IActionResult> OnGet()
        {
            ViewModel = await complexRepository.GetTransactionsStatisticsAsync();

            return Page();
        }
    }
}
