using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.Extensions.Localization;
using System.Linq;

namespace HumHum.Backend.Services
{
    public class AccountService : IAccountService
    {
        private readonly IStringLocalizer<SharedResource> localizer;

        public AccountService(IStringLocalizer<SharedResource> localizer)
        {
            this.localizer = localizer;
        }

        public AccountCheckResult CheckCaptainAccount(Captain captain, bool allowPendingAccount = false,
            bool checkIsFree = false, bool checkDocuments = false)
        {
            AccountCheckResult result = new AccountCheckResult()
            {
                Error = false,
                Code = ApiCodes.Success,
            };

            if (captain == null)
            {
                result.Error = true;
                result.Code = ApiCodes.AccountDoesNotExist;
                result.Message = localizer["errorAccountNotFound"];
            }
            else if (captain.AccountStatus != AccountStatus.Active && !(allowPendingAccount == true && captain.AccountStatus == AccountStatus.Pending))
            {
                result.Error = true;
                result.Code = captain.AccountStatus == AccountStatus.Blocked ? ApiCodes.AccountIsBlocked : ApiCodes.AccountIsPending;
                result.Message = captain.AccountStatus == AccountStatus.Blocked ? localizer["errorBlockedAccount"] : localizer["errorPendingAccount"];
            }
            else if (checkIsFree && captain.CurrentOrders?.Count > 0)
            {
                result.Error = true;
                result.Code = ApiCodes.OngoingOrder;
                result.Message = localizer["errorOngoingOrder"];
            }

            return result;
        }

        public AccountCheckResult CheckClientAccount(Client client, bool allowPendingAccount = false)
        {
            AccountCheckResult result = new AccountCheckResult()
            {
                Error = false,
                Code = ApiCodes.Success
            };

            if (client == null)
            {
                result.Error = true;
                result.Code = ApiCodes.AccountDoesNotExist;
                result.Message = localizer["errorAccountNotFound"];
            }
            else if (client.AccountStatus != AccountStatus.Active && !(allowPendingAccount == true && client.AccountStatus == AccountStatus.Pending))
            {
                result.Error = true;
                result.Code = client.AccountStatus == AccountStatus.Blocked ? ApiCodes.AccountIsBlocked : ApiCodes.AccountIsPending;
                result.Message = client.AccountStatus == AccountStatus.Blocked ? localizer["errorBlockedAccount"] : localizer["errorPendingAccount"];
            }

            return result;
        }

        public AccountCheckResult CheckEmployeeAccount(Employee employee, bool allowPendingAccount = false)
        {
            AccountCheckResult result = new AccountCheckResult()
            {
                Error = false,
                Code = ApiCodes.Success
            };

            if (employee == null)
            {
                result.Error = true;
                result.Code = ApiCodes.AccountDoesNotExist;
                result.Message = localizer["errorAccountNotFound"];
            }
            else if (employee.AccountStatus != AccountStatus.Active && !(allowPendingAccount == true && employee.AccountStatus == AccountStatus.Pending))
            {
                result.Error = true;
                result.Code = employee.AccountStatus == AccountStatus.Blocked ? ApiCodes.AccountIsBlocked : ApiCodes.AccountIsPending;
                result.Message = employee.AccountStatus == AccountStatus.Blocked ? localizer["errorBlockedAccount"] : localizer["errorPendingAccount"];
            }
            else
            {
                EmployeePermission permission = employee.Permissions.Where(p => p.Code == Employee.OrdersPermission).FirstOrDefault();

                if (permission == null || !permission.IsEnabled || !permission.ReadAccess || !permission.WriteAccess)
                {
                    result.Error = true;
                    result.Code = ApiCodes.NotAuthorizedEmployee;
                    result.Message = localizer["errorNotAuthroizedOrdersEmployee"];
                }
            }

            return result;
        }
    }
}
