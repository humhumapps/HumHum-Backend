using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins.Stores;
using HumHum.Backend.ViewModels.Shared.Transactions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class TransactionsRepository : ITransactionsRepository
    {
        private readonly MongoDatabaseRepository repository;
        private readonly ILogger<TransactionsRepository> logger;

        public TransactionsRepository(IOptions<MongoConnectionSettings> settings, ILogger<TransactionsRepository> logger)
        {
            this.logger = logger;

            repository = new MongoDatabaseRepository(settingsOptions: settings, logger: logger);
        }

        public async Task<DatabaseOperationResult> AddCaptainPayment(CaptainPayment captainPayment, bool changeFreezedAccount = false)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                await repository.CaptainsPayments.InsertOneAsync(session, captainPayment);

                decimal paymentsSum = await repository.CaptainsPayments.AsQueryable(session)
                    .Where(cp => cp.CaptainId == captainPayment.CaptainId).SumAsync(cp => cp.Amount);

                decimal duesSum = await repository.CaptainsDues.AsQueryable(session)
                    .Where(cd => cd.CaptainId == captainPayment.CaptainId).SumAsync(cd => cd.Amount);

                decimal walletBalance = Math.Round(paymentsSum - duesSum, 2, MidpointRounding.ToPositiveInfinity);

                Expression<Func<Captain, bool>> captainFilter = c => c.Id == captainPayment.CaptainId;

                UpdateDefinition<Captain> captainUpdate = Builders<Captain>.Update.Set(c => c.Wallet, walletBalance);

                if (changeFreezedAccount && walletBalance >= 0)
                {
                    captainUpdate = captainUpdate.Set(c => c.IsFreezed, false);
                }

                UpdateResult updateCaptainResult = await repository.Captains.UpdateOneAsync(session, captainFilter, captainUpdate);

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = updateCaptainResult.IsAcknowledged;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.TransactionsRepository, ex,
                    "Error in transactions repository, failed to add captain payment");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, abortException, "Failed to abort transaction");
                }
            }
            finally
            {
                try
                {
                    session?.Dispose();
                }
                catch (Exception disposeException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> AddCaptainDue(CaptainDue captainDue)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                await repository.CaptainsDues.InsertOneAsync(session, captainDue);

                decimal paymentsSum = await repository.CaptainsPayments.AsQueryable(session)
                    .Where(cp => cp.CaptainId == captainDue.CaptainId).SumAsync(cp => cp.Amount);

                decimal duesSum = await repository.CaptainsDues.AsQueryable(session)
                    .Where(cd => cd.CaptainId == captainDue.CaptainId).SumAsync(cd => cd.Amount);

                decimal walletBalance = Math.Round(paymentsSum - duesSum, 2, MidpointRounding.ToPositiveInfinity);

                Expression<Func<Captain, bool>> captainFilter = c => c.Id == captainDue.CaptainId;

                UpdateDefinition<Captain> captainUpdate = Builders<Captain>.Update.Set(c => c.Wallet, walletBalance);

                UpdateResult updateCaptainResult = await repository.Captains.UpdateOneAsync(session, captainFilter, captainUpdate);

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = updateCaptainResult.IsAcknowledged;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.TransactionsRepository, ex,
                    "Error in transactions repository, failed to add captain due");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, abortException, "Failed to abort transaction");
                }
            }
            finally
            {
                try
                {
                    session?.Dispose();
                }
                catch (Exception disposeException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> AddClientPayment(ClientPayment clientPayment)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                await repository.ClientsPayments.InsertOneAsync(session, clientPayment);

                decimal paymentsSum = await repository.ClientsPayments.AsQueryable(session)
                    .Where(cp => cp.ClientId == clientPayment.ClientId).SumAsync(cp => cp.Amount);

                decimal duesSum = await repository.ClientsDues.AsQueryable(session)
                    .Where(cd => cd.ClientId == clientPayment.ClientId).SumAsync(cd => cd.Amount);

                decimal walletBalance = Math.Round(paymentsSum - duesSum, 2, MidpointRounding.ToPositiveInfinity);

                Expression<Func<Client, bool>> clientFilter = c => c.Id == clientPayment.ClientId;

                UpdateDefinition<Client> clientUpdate = Builders<Client>.Update.Set(c => c.Wallet, walletBalance);

                UpdateResult updateClientResult = await repository.Clients.UpdateOneAsync(session, clientFilter, clientUpdate);

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = updateClientResult.IsAcknowledged;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.TransactionsRepository, ex,
                    "Error in transactions repository, failed to add client payment");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, abortException, "Failed to abort transaction");
                }
            }
            finally
            {
                try
                {
                    session?.Dispose();
                }
                catch (Exception disposeException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> AddClientDue(ClientDue clientDue)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                await repository.ClientsDues.InsertOneAsync(session, clientDue);

                decimal paymentsSum = await repository.ClientsPayments.AsQueryable(session)
                    .Where(cp => cp.ClientId == clientDue.ClientId).SumAsync(cp => cp.Amount);

                decimal duesSum = await repository.ClientsDues.AsQueryable(session)
                    .Where(cd => cd.ClientId == clientDue.ClientId).SumAsync(cd => cd.Amount);

                decimal walletBalance = Math.Round(paymentsSum - duesSum, 2, MidpointRounding.ToPositiveInfinity);

                Expression<Func<Client, bool>> clientFilter = c => c.Id == clientDue.ClientId;

                UpdateDefinition<Client> clientUpdate = Builders<Client>.Update.Set(c => c.Wallet, walletBalance);

                UpdateResult updateClientResult = await repository.Clients.UpdateOneAsync(session, clientFilter, clientUpdate);

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = updateClientResult.IsAcknowledged;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.TransactionsRepository, ex,
                    "Error in transactions repository, failed to add client due");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, abortException, "Failed to abort transaction");
                }
            }
            finally
            {
                try
                {
                    session?.Dispose();
                }
                catch (Exception disposeException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> AddStorePayment(StorePayment storePayment)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                await repository.StoresPayments.InsertOneAsync(session, storePayment);

                decimal paymentsSum = await repository.StoresPayments.AsQueryable(session)
                    .Where(sp => sp.StoreId == storePayment.StoreId).SumAsync(sp => sp.Amount);

                decimal duesSum = await repository.StoresDues.AsQueryable(session)
                    .Where(sd => sd.StoreId == storePayment.StoreId).SumAsync(sd => sd.Amount);

                decimal walletBalance = Math.Round(paymentsSum - duesSum, 2, MidpointRounding.ToPositiveInfinity);

                Expression<Func<Store, bool>> storeFilter = s => s.Id == storePayment.StoreId;

                UpdateDefinition<Store> storeUpdate = Builders<Store>.Update.Set(s => s.Wallet, walletBalance);

                UpdateResult updateStoreResult = await repository.Stores.UpdateOneAsync(session, storeFilter, storeUpdate);

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = updateStoreResult.IsAcknowledged;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.TransactionsRepository, ex,
                    "Error in transactions repository, failed to add store payment");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, abortException, "Failed to abort transaction");
                }
            }
            finally
            {
                try
                {
                    session?.Dispose();
                }
                catch (Exception disposeException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> AddStoreDue(StoreDue storeDue)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                await repository.StoresDues.InsertOneAsync(session, storeDue);

                decimal paymentsSum = await repository.StoresPayments.AsQueryable(session)
                    .Where(sp => sp.StoreId == storeDue.StoreId).SumAsync(sp => sp.Amount);

                decimal duesSum = await repository.StoresDues.AsQueryable(session)
                    .Where(sd => sd.StoreId == storeDue.StoreId).SumAsync(sd => sd.Amount);

                decimal walletBalance = Math.Round(paymentsSum - duesSum, 2, MidpointRounding.ToPositiveInfinity);

                Expression<Func<Store, bool>> storeFilter = s => s.Id == storeDue.StoreId;

                UpdateDefinition<Store> storeUpdate = Builders<Store>.Update.Set(s => s.Wallet, walletBalance);

                UpdateResult updateStoreResult = await repository.Stores.UpdateOneAsync(session, storeFilter, storeUpdate);

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = updateStoreResult.IsAcknowledged;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.TransactionsRepository, ex,
                    "Error in transactions repository, failed to add store due");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, abortException, "Failed to abort transaction");
                }
            }
            finally
            {
                try
                {
                    session?.Dispose();
                }
                catch (Exception disposeException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> AddCompanyPayment(CompanyPayment companyPayment)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                await repository.CompaniesPayments.InsertOneAsync(session, companyPayment);

                decimal paymentsSum = await repository.CompaniesPayments.AsQueryable(session)
                    .Where(cp => cp.CompanyId == companyPayment.CompanyId).SumAsync(cp => cp.Amount);

                decimal duesSum = await repository.CompaniesDues.AsQueryable(session)
                    .Where(cd => cd.CompanyId == companyPayment.CompanyId).SumAsync(cd => cd.Amount);

                decimal walletBalance = Math.Round(paymentsSum - duesSum, 2, MidpointRounding.ToPositiveInfinity);

                Expression<Func<Company, bool>> companyFilter = c => c.Id == companyPayment.CompanyId;

                UpdateDefinition<Company> companyUpdate = Builders<Company>.Update.Set(c => c.Wallet, walletBalance);

                UpdateResult updateCompanyResult = await repository.Companies.UpdateOneAsync(session, companyFilter, companyUpdate);

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = updateCompanyResult.IsAcknowledged;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.TransactionsRepository, ex,
                    "Error in transactions repository, failed to add company payment");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, abortException, "Failed to abort transaction");
                }
            }
            finally
            {
                try
                {
                    session?.Dispose();
                }
                catch (Exception disposeException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> AddCompanyDue(CompanyDue companyDue)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                await repository.CompaniesDues.InsertOneAsync(session, companyDue);

                decimal paymentsSum = await repository.CompaniesPayments.AsQueryable(session)
                    .Where(cp => cp.CompanyId == companyDue.CompanyId).SumAsync(cp => cp.Amount);

                decimal duesSum = await repository.CompaniesDues.AsQueryable(session)
                    .Where(cd => cd.CompanyId == companyDue.CompanyId).SumAsync(cd => cd.Amount);

                decimal walletBalance = Math.Round(paymentsSum - duesSum, 2, MidpointRounding.ToPositiveInfinity);

                Expression<Func<Company, bool>> companyFilter = c => c.Id == companyDue.CompanyId;

                UpdateDefinition<Company> companyUpdate = Builders<Company>.Update.Set(c => c.Wallet, walletBalance);

                UpdateResult updateCompanyResult = await repository.Companies.UpdateOneAsync(session, companyFilter, companyUpdate);

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = updateCompanyResult.IsAcknowledged;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.TransactionsRepository, ex,
                    "Error in transactions repository, failed to add company due");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, abortException, "Failed to abort transaction");
                }
            }
            finally
            {
                try
                {
                    session?.Dispose();
                }
                catch (Exception disposeException)
                {
                    logger.LogWarning(LoggingEvents.TransactionsRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<TransactionsViewModel> GetTransactions<TPayment, TDue>(int page, int pageSize,
            FilterDefinition<TPayment> paymentsFilter, ProjectionDefinition<TPayment, TransactionViewModel> paymentsProjection,
            FilterDefinition<TDue> duesFilter, ProjectionDefinition<TDue, TransactionViewModel> duesProjection) where TPayment : IDocument where TDue : IDocument
        {
            try
            {
                var paymentsPipeline = PipelineDefinition<TPayment, TransactionViewModel>.Create(new IPipelineStageDefinition[]
                    {
                        PipelineStageDefinitionBuilder.Match(paymentsFilter),
                        PipelineStageDefinitionBuilder.Project(paymentsProjection)
                    });


                IAggregateFluent<TransactionViewModel> aggregation = repository.Database
                    .GetCollection<TDue>().Aggregate()
                    .Match(duesFilter)
                    .Project(duesProjection)
                    .UnionWith(repository.Database.GetCollection<TPayment>(), paymentsPipeline);

                var groupStage = new BsonDocumentPipelineStageDefinition<TransactionViewModel, TransactionsSummary>(
                    BsonDocument.Parse("{ $group: { _id: null, \"DuesSum\": { $sum: { $cond: [ { $eq: [ \"$TransactionType\", 0 ] }, \"$Amount\", 0 ] } }, \"PaymentsSum\": { $sum: { $cond: [ { $eq: [ \"$TransactionType\", 1 ] }, \"$Amount\", 0 ] } } } }")
                    );

                var transactionsSummaryFacet = AggregateFacet.Create("transactions_summary", PipelineDefinition<TransactionViewModel, TransactionsSummary>.Create(new List<IPipelineStageDefinition> {
                    groupStage
                }));

                var countFacet = AggregateFacet.Create("count",
                    PipelineDefinition<TransactionViewModel, AggregateCountResult>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Count<TransactionViewModel>(),
                    }));

                page = page > 0 ? page : 1;
                pageSize = pageSize > 0 ? pageSize : Application.DefaultApiPageSize;

                var paginationFacet = AggregateFacet.Create("pagination", PipelineDefinition<TransactionViewModel, TransactionViewModel>
                    .Create(new List<IPipelineStageDefinition>
                    {
                        PipelineStageDefinitionBuilder.Skip<TransactionViewModel>((page - 1) * pageSize),
                        PipelineStageDefinitionBuilder.Limit<TransactionViewModel>(pageSize)
                    }));

                List<AggregateFacetResults> aggregationResults = await aggregation
                    .SortByDescending(t => t.TimeAdded)
                    .Facet(countFacet, paginationFacet, transactionsSummaryFacet)
                    .ToListAsync();

                long count = aggregationResults.First()
                    .Facets.First(x => x.Name == "count")
                    .Output<AggregateCountResult>()
                    ?.FirstOrDefault()
                    ?.Count ?? 0;

                IReadOnlyList<TransactionViewModel> documents = aggregationResults.First()
                    .Facets.First(x => x.Name == "pagination")
                    .Output<TransactionViewModel>();

                TransactionsSummary summary = aggregationResults.First()
                    .Facets.First(x => x.Name == "transactions_summary")
                    .Output<TransactionsSummary>().FirstOrDefault() ?? new TransactionsSummary();

                TransactionsViewModel model = new TransactionsViewModel()
                {
                    Summary = summary,
                    Transactions = new(count, documents)
                };

                return model;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.TransactionsRepository, ex, "Error in transactions repository, couldn't get transactions");
            }

            return new TransactionsViewModel()
            {
                Summary = new TransactionsSummary()
                {
                    PaymentsSum = 0,
                    DuesSum = 0
                },
                Transactions = (0, Array.Empty<TransactionViewModel>())
            };
        }

        public async Task<TaxesTransactionsViewModel> GetTaxes(int page, int pageSize,
            string storeId, DateTime? from, DateTime? to)
        {
            try
            {
                FilterDefinition<Order> ordersFilter = Builders<Order>.Filter.Where(o => o.EmployeeId != null
                    && o.CaptainId != null
                    && o.VatValue != null
                    && (o.OrderStatus == OrderStatus.CaptainDroppedOff || o.OrderStatus == OrderStatus.CanceledByClient
                        || o.OrderStatus == OrderStatus.CanceledByCaptain));

                FilterDefinition<TaxIncome> taxesIncomesFilter = Builders<TaxIncome>.Filter.Empty;

                if (ObjectId.TryParse(storeId, out ObjectId storeObjectId))
                {
                    ordersFilter &= Builders<Order>.Filter.Eq(o => o.StoreId, storeObjectId);
                }

                if (from != null)
                {
                    DateTime fromUtc = from.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                    ordersFilter &= Builders<Order>.Filter.Gt(o => o.ConfirmationTime, fromUtc);
                    taxesIncomesFilter = Builders<TaxIncome>.Filter.Gt(o => o.PaymentTime, fromUtc);
                }

                if (to != null)
                {
                    DateTime toUtc = to.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                    ordersFilter &= Builders<Order>.Filter.Lt(o => o.ConfirmationTime, toUtc);
                    taxesIncomesFilter &= Builders<TaxIncome>.Filter.Lt(o => o.PaymentTime, toUtc);
                }

                ProjectionDefinition<Order, TaxTransactionViewModel> ordersProjection =
                    new BsonDocumentProjectionDefinition<Order, TaxTransactionViewModel>(
                        BsonDocument.Parse("{\"_id\" : 1, \"Store\": \"$PickUpLocation.Name\", \"PaymentTime\" : \"$ConfirmationTime\", \"Amount\" : \"$VatValue\", \"SerialNumber\" : 1, \"TransactionType\": { $literal: 1 } }")
                    );

                /*                var taxTransactionStoreIdField = new ExpressionFieldDefinition<TaxTransactionViewModel, ObjectId?>(t => t.StoreId).RenderField();

                                var storeIdField = new ExpressionFieldDefinition<Store, ObjectId>(s => s.Id).RenderField();

                                var storeResultField = new ExpressionFieldDefinition<TaxTransactionViewModel, StoreDataViewModel>(t => t.Store).RenderField();

                                var lookUpStoreStage = PipelineStageDefinitionBuilder.Lookup<TaxTransactionViewModel, Store, BsonDocument>
                                    (repository.Stores, taxTransactionStoreIdField, storeIdField, storeResultField);

                                var unwindOptions = new AggregateUnwindOptions<TaxTransactionViewModel>()
                                {
                                    PreserveNullAndEmptyArrays = true
                                };

                                var unwindStoreStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, TaxTransactionViewModel>(storeResultField, unwindOptions);*/

                ProjectionDefinition<TaxIncome, TaxTransactionViewModel> taxesIncomesProjection =
                    new BsonDocumentProjectionDefinition<TaxIncome, TaxTransactionViewModel>(
                        BsonDocument.Parse("{ \"_id\" : 1, \"Amount\" : 1, \"Note\" : 1, \"PaymentTime\" : 1, \"SerialNumber\" : 1, \"TransactionType\": { $literal: 0 } }")
                    );

                var taxIncomesPipeline = PipelineDefinition<TaxIncome, TaxTransactionViewModel>.Create(new IPipelineStageDefinition[]
                    {
                        PipelineStageDefinitionBuilder.Match(taxesIncomesFilter),
                        PipelineStageDefinitionBuilder.Project(taxesIncomesProjection)
                    });

                IAggregateFluent<TaxTransactionViewModel> aggregation = repository.Database
                    .GetCollection<Order>().Aggregate()
                    .Match(ordersFilter)
                    .Project(ordersProjection)
                    //.AppendStage(lookUpStoreStage)
                    //.AppendStage(unwindStoreStage)
                    .UnionWith(repository.Database.GetCollection<TaxIncome>(), taxIncomesPipeline);

                var groupStage = new BsonDocumentPipelineStageDefinition<TaxTransactionViewModel, TaxesTransactionsSummary>(
                    BsonDocument.Parse("{ $group: { _id: null, \"TotalIncomes\": { $sum: { $cond: [ { $eq: [ \"$TransactionType\", 0 ] }, \"$Amount\", 0 ] } }, \"TotalExpenses\": { $sum: { $cond: [ { $eq: [ \"$TransactionType\", 1 ] }, \"$Amount\", 0 ] } } } }")
                    );

                string taxesSummaryResultField = new ExpressionFieldDefinition<TaxesTransactionsViewModel, TaxesTransactionsSummary>(t => t.Summary).RenderField();

                var unwindTaxesSummaryStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, TaxesTransactionsViewModel>(taxesSummaryResultField);

                var taxesSummaryFacet = AggregateFacet.Create("taxes_summary", PipelineDefinition<TaxTransactionViewModel, TaxesTransactionsSummary>.Create(new List<IPipelineStageDefinition> {
                    groupStage
                }));

                var countFacet = AggregateFacet.Create("count",
                    PipelineDefinition<TaxTransactionViewModel, AggregateCountResult>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Count<TaxTransactionViewModel>(),
                    }));

                page = page > 0 ? page : 1;
                pageSize = pageSize > 0 ? pageSize : Application.DefaultApiPageSize;

                var paginationFacet = AggregateFacet.Create("pagination", PipelineDefinition<TaxTransactionViewModel, TaxTransactionViewModel>
                    .Create(new List<IPipelineStageDefinition>
                    {
                        PipelineStageDefinitionBuilder.Skip<TaxTransactionViewModel>((page - 1) * pageSize),
                        PipelineStageDefinitionBuilder.Limit<TaxTransactionViewModel>(pageSize)
                    }));

                List<AggregateFacetResults> aggregationResults = await aggregation
                    .SortByDescending(t => t.PaymentTime)
                    .Facet(countFacet, paginationFacet, taxesSummaryFacet)
                    .ToListAsync();

                long count = aggregationResults.First()
                    .Facets.First(x => x.Name == "count")
                    .Output<AggregateCountResult>()
                    ?.FirstOrDefault()
                    ?.Count ?? 0;

                IReadOnlyList<TaxTransactionViewModel> documents = aggregationResults.First()
                    .Facets.First(x => x.Name == "pagination")
                    .Output<TaxTransactionViewModel>();

                TaxesTransactionsSummary summary = aggregationResults.First()
                    .Facets.First(x => x.Name == "taxes_summary")
                    .Output<TaxesTransactionsSummary>().FirstOrDefault() ?? new TaxesTransactionsSummary();

                TaxesTransactionsViewModel model = new TaxesTransactionsViewModel()
                {
                    Summary = summary,
                    Taxes = new(count, documents)
                };

                return model;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.TransactionsRepository, ex, "Error in transactions repository, couldn't get taxes");
            }

            return new TaxesTransactionsViewModel()
            {
                Summary = new TaxesTransactionsSummary()
                {
                    TotalIncomes = 0,
                    TotalExpenses = 0
                },
                Taxes = (0, Array.Empty<TaxTransactionViewModel>())
            };
        }
    }
}
