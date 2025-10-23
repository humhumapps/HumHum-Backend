using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Employees;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Shared.Transactions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Partners.Controllers
{
    [Area("Partners")]
    [Authorize(AuthenticationSchemes = Global.PartnersEmployeesScheme, Policy = Global.PartnerEmployeePolicy, Roles = Global.PartnerEmployeeRole)]
    public class TransactionsController : Controller
    {
        private readonly IDatabaseRepository<Branch> branchesRepository;
        private readonly IDatabaseRepository<Employee> employeesRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public TransactionsController(IDatabaseRepository<Branch> branchesRepository,
            IDatabaseRepository<Employee> employeesRepository, IAccountService accountService,
            IStringLocalizer<SharedResource> localizer)
        {
            this.branchesRepository = branchesRepository;
            this.employeesRepository = employeesRepository;
            this.accountService = accountService;
            this.localizer = localizer;
        }

        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetTransactions([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromServices] IDatabaseRepository<StoreDue> duesRepository,
            [FromServices] IDatabaseRepository<StorePayment> paymentsRepository,
            int page = 1)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Employee, bool>> filter = e => e.Uid == uid;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            Expression<Func<Branch, bool>> branchFilter = b => b.EmployeeId == employee.Id;

            Expression<Func<Branch, ObjectId>> branchKey = b => b.StoreId;

            Expression<Func<Store, ObjectId>> storeKey = s => s.Id;

            Expression<Func<Branch, Store, EmployeeStoreModel>> resultSelector = (b, s) => new EmployeeStoreModel()
            {
                Id = b.Id,
                StoreId = s.Id,
                EmployeeId = b.EmployeeId,
                Wallet = s.Wallet
            };

            EmployeeStoreModel storeModel = await branchesRepository
                .GetOneJoinedAsync(branchFilter, branchKey, storeKey, resultSelector);

            if (storeModel == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.NotAuthorizedEmployee,
                    Messages = new() { localizer["errorNotAuthroizedTransactionsEmployee"] }
                };
            }

            Expression<Func<StoreDue, bool>> duesFilter = sd => sd.StoreId == employee.Id;

            SortDefinition<StoreDue> duesSort = Builders<StoreDue>.Sort.Descending(sd => sd.TimeAdded);

            List<StoreDue> dues = await duesRepository.GetManyAsync(duesFilter, sort: duesSort, limit: 10);

            Expression<Func<StorePayment, bool>> paymentsFilter = sp => sp.StoreId == employee.Id;

            SortDefinition<StorePayment> paymentsSort = Builders<StorePayment>.Sort.Descending(sp => sp.PaymentTime);

            List<StorePayment> payments = await paymentsRepository.GetManyAsync(paymentsFilter, sort: paymentsSort, limit: 10);

            List<TransactionViewModel> transactions = new List<TransactionViewModel>();

            transactions.AddRange(payments.Select(p => new TransactionViewModel()
            {
                Id = p.Id,
                TransactionType = TransactionType.Payment,
                OrderId = p.OrderId,
                SerialNumber = p.SerialNumber,
                Amount = p.Amount,
                TimeAdded = p.PaymentTime,
                TypeDescription = localizer[StorePayment.GetPaymentTypeDescription((int)p.PaymentType, p.OtherPaymentType)],
                Note = p.Note
            }));

            transactions.AddRange(dues.Select(d => new TransactionViewModel()
            {
                Id = d.Id,
                TransactionType = TransactionType.Due,
                OrderId = d.OrderId,
                SerialNumber = d.SerialNumber,
                Amount = d.Amount,
                TimeAdded = d.TimeAdded,
                TypeDescription = localizer[StoreDue.GetDueTypeDescription((int)d.DueType, d.OtherDueType)],
                Note = d.Note
            }));

            transactions = transactions.OrderByDescending(t => t.TimeAdded).Take(10).ToList();

            PaginationModel<TransactionViewModel> model = new PaginationModel<TransactionViewModel>(1,
                10, Math.Min(transactions.Count, 10), transactions);

            apiResponse = new ApiResponse()
            {
                Code = ApiCodes.Success,
                Data = model,
                Values = new()
                {
                    { Parameters.WalletBalance, storeModel.Wallet ?? 0M }
                }
            };

            return new JsonResult(apiResponse);
        }
    }
}
