using HumHum.Backend.DataModels;
using HumHum.Backend.Models;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface ICaptainsFeesCalculator
    {
        Task<CaptainFeesCalculations> SalaryCaptainContractedStore(Order order);

        Task<CaptainFeesCalculations> SalaryCaptainNotContractedStore(Order order);

        Task<CaptainFeesCalculations> FreelancerCaptainContractedStore(Order order);

        Task<CaptainFeesCalculations> FreelancerCaptainNotContractedStore(Order order);
    }
}
