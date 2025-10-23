using HumHum.Backend.DataModels;
using HumHum.Backend.Models;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IGrubtechBranchesRepository
    {
        Task<GrubtechBranchProducts> GetBranchProducts(FilterDefinition<GrubtechBranchProducts> branchProductsFilter);

        Task<DatabaseOperationResult> ClearGrubtechMenu(ObjectId branchId, string grubtechBranchId, string menuId);

        Task<DatabaseOperationResult> InsertOrUpdateGrubtechMenu(ObjectId branchId, string grubtechBranchId, GrubtechBranchProducts menu);
    }
}
