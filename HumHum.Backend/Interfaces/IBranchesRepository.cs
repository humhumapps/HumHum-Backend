using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins.Stores;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IBranchesRepository
    {
        Task<DatabaseOperationResult> AddBranchAsync(AddBranchViewModel model);

        Task<DatabaseOperationResult> UpdateBranchAsync(EditBranchViewModel model);

        Task<DatabaseOperationResult> UpdateBranchesCitiesAsync();

        Task MakeBranchesProductsAvailable();
    }
}
