using HumHum.Backend.DataModels;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins.Stores;
using HumHum.Backend.ViewModels.Shared.Transactions;
using MongoDB.Driver;
using System;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface ITransactionsRepository
    {
        Task<DatabaseOperationResult> AddCaptainPayment(CaptainPayment captainPayment, bool changeFreezedAccount = false);

        Task<DatabaseOperationResult> AddCaptainDue(CaptainDue captainDue);

        Task<DatabaseOperationResult> AddClientPayment(ClientPayment clientPayment);

        Task<DatabaseOperationResult> AddClientDue(ClientDue clientDue);

        Task<DatabaseOperationResult> AddStorePayment(StorePayment storePayment);

        Task<DatabaseOperationResult> AddStoreDue(StoreDue storeDue);

        Task<DatabaseOperationResult> AddCompanyPayment(CompanyPayment companyPayment);

        Task<DatabaseOperationResult> AddCompanyDue(CompanyDue companyDue);

        Task<TransactionsViewModel> GetTransactions<TPayment, TDue>(int page, int pageSize,
                    FilterDefinition<TPayment> paymentsFilter, ProjectionDefinition<TPayment, TransactionViewModel> paymentsProjection,
                    FilterDefinition<TDue> duesFilter, ProjectionDefinition<TDue, TransactionViewModel> duesProjection) where TPayment : IDocument where TDue : IDocument;

        Task<TaxesTransactionsViewModel> GetTaxes(int page, int pageSize, string storeId, DateTime? from, DateTime? to);
    }
}
