using HumHum.Backend.ViewModels;
using HumHum.Backend.ViewModels.Admins.Stores.Products;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IImportProductsService
    {
        public Task<ContentResponse> ImportProductsAsync(ImportProductsViewModel model);
    }
}
