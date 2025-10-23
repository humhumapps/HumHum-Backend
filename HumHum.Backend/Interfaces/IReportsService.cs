using HumHum.Backend.ViewModels.Admins.Reports;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IReportsService
    {
        Task<ReportResultViewModel> GetOrdersReport(ReportViewModel model);

        Task<ReportResultViewModel> GetContractedStoresReport(ReportViewModel model);

        Task<ReportResultViewModel> GetCaptainsReport(ReportViewModel model);

        Task<ReportResultViewModel> GetStoresReport(ReportViewModel model);

        Task<ReportResultViewModel> GetStoresDetailsReport(string storesStatus, string search, string storesType, string sort);

        Task<ReportResultViewModel> GetOneCaptainReport(ReportViewModel model);

        Task<ReportResultViewModel> GetOneStoreReport(ReportViewModel model);

        Task<ReportResultViewModel> GetEmployeesReport();
    }
}
