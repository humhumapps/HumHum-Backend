using HumHum.Backend.DataModels;
using HumHum.Backend.Models;

namespace HumHum.Backend.Interfaces
{
    public interface IAccountService
    {
        public AccountCheckResult CheckCaptainAccount(Captain captain, bool allowPendingAccount = false,
            bool checkIsFree = false, bool checkDocuments = false);

        public AccountCheckResult CheckClientAccount(Client client, bool allowPendingAccount = false);

        public AccountCheckResult CheckEmployeeAccount(Employee employee, bool allowPendingAccount = false);
    }
}
