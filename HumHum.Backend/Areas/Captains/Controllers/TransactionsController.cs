using HumHum.Backend.ApiModels;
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

namespace HumHum.Backend.Areas.Captains.Controllers
{
    [Area("Captains")]
    [Authorize(AuthenticationSchemes = Global.CaptainsScheme, Policy = Global.CaptainPolicy, Roles = Global.CaptainRole)]
    public class TransactionsController : Controller
    {
        private readonly IDatabaseRepository<Captain> captainsRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public TransactionsController(IDatabaseRepository<Captain> captainsRepository, IAccountService accountService,
            IStringLocalizer<SharedResource> localizer)
        {
            this.captainsRepository = captainsRepository;
            this.accountService = accountService;
            this.localizer = localizer;
        }


        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetTransactions([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromServices] IDatabaseRepository<CaptainDue> duesRepository,
            [FromServices] IDatabaseRepository<CaptainPayment> paymentsRepository,
            int page = 1)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Captain, bool>> filter = c => c.Uid == uid;

            Captain captain = await captainsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckCaptainAccount(captain);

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

            Expression<Func<CaptainDue, bool>> duesFilter = cd => cd.CaptainId == captain.Id;

            SortDefinition<CaptainDue> duesSort = Builders<CaptainDue>.Sort.Descending(cd => cd.TimeAdded);

            List<CaptainDue> dues = await duesRepository.GetManyAsync(duesFilter, sort: duesSort, limit: 10);

            Expression<Func<CaptainPayment, bool>> paymentsFilter = cp => cp.CaptainId == captain.Id;

            SortDefinition<CaptainPayment> paymentsSort = Builders<CaptainPayment>.Sort.Descending(cp => cp.PaymentTime);

            List<CaptainPayment> payments = await paymentsRepository.GetManyAsync(paymentsFilter, sort: paymentsSort, limit: 10);

            List<TransactionViewModel> transactions = new List<TransactionViewModel>();

            transactions.AddRange(payments.Select(p => new TransactionViewModel()
            {
                Id = p.Id,
                TransactionType = TransactionType.Payment,
                OrderId = p.OrderId,
                SerialNumber = p.SerialNumber,
                Amount = p.Amount,
                TimeAdded = p.PaymentTime,
                TypeDescription = localizer[CaptainPayment.GetPaymentTypeDescription((int)p.PaymentType, p.OtherPaymentType)],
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
                TypeDescription = localizer[CaptainDue.GetDueTypeDescription((int)d.DueType, d.OtherDueType)],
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
                    { Parameters.WalletBalance, captain.Wallet }
                }
            };

            return new JsonResult(apiResponse);
        }
    }
}
