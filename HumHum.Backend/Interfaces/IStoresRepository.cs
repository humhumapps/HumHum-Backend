using HumHum.Backend.ApiModels.Clients;
using HumHum.Backend.ApiModels.Clients.Orders;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins.Employees;
using HumHum.Backend.ViewModels.Admins.Stores;
using HumHum.Backend.ViewModels.Shared.Stores;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IStoresRepository
    {
        Task<(long count, IReadOnlyList<StoreViewModel> stores)> GetStoresAsync(int page, int pageSize,
                   FilterDefinition<Store> storesFilter, FilterDefinition<StoreViewModel> storesViewModelsFilter,
                   string sort);

        Task<(long count, IReadOnlyList<BranchModel> branches)> GetBranchesAsync(int page, int pageSize,
            GeoNearOptions options, FilterDefinition<BranchModel> filter, ObjectId? clientId, List<OrderWithOffer> orders);

        Task<BranchModel> GetNearestBranchAsync(ObjectId storeId, GeoNearOptions options);

        Task<List<BranchViewModel>> GetStoreBranchesAsync(FilterDefinition<Branch> branchesFilter);

        Task<List<EmployeeDetailsViewModel>> GetEmployeesWithBranches();

        Task<DatabaseOperationResult> UpdateStoreCategoryAsync(ObjectId categoryId, EditStoreCategoryViewModel model, string imageUrl);
    }
}
