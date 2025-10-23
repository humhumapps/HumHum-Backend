using HumHum.Backend.Models;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IAppService
    {
        Task<bool> CheckAppVerionAsync(App application, int appVersion);
    }
}
