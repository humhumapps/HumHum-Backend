using HumHum.Backend.ApiModels.Captains.Orders;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins;
using HumHum.Backend.ViewModels.Admins.Captains;
using HumHum.Backend.ViewModels.Admins.Clients;
using HumHum.Backend.ViewModels.Managers;
using HumHum.Backend.ViewModels.Managers.Orders;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Shared.Captains;
using HumHum.Backend.ViewModels.Shared.Orders;
using HumHum.Backend.ViewModels.Shared.Transactions;
using Microsoft.CodeAnalysis;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.GeoJsonObjectModel;
using MongoDB.Driver.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class ComplexQueriesRepository : IComplexQueriesRepository
    {
        private readonly ILogger<ComplexQueriesRepository> logger;
        private readonly MongoDatabaseRepository repository;

        public ComplexQueriesRepository(IOptions<MongoConnectionSettings> settings,
            ILogger<ComplexQueriesRepository> logger)
        {
            this.logger = logger;

            repository = new MongoDatabaseRepository(settingsOptions: settings, logger: logger);
        }

        public async Task<StatisticsViewModel> GetStatisticsAsync()
        {
            StatisticsViewModel viewModel;

            /*            var allOrdersFacet = AggregateFacet.Create("TotalOrders", PipelineDefinition<Order, AggregateCountResult>.Create(new IPipelineStageDefinition[] {
                            PipelineStageDefinitionBuilder.Match<Order>(o => true),
                            PipelineStageDefinitionBuilder.Count<Order>(),
                        }));

                        var completedOrdersFacet = AggregateFacet.Create("CompletedOrders", PipelineDefinition<Order, AggregateCountResult>.Create(new IPipelineStageDefinition[] {
                            PipelineStageDefinitionBuilder.Match<Order>(o => o.OrderStatus == OrderStatus.DriverDroppedOff),
                            PipelineStageDefinitionBuilder.Count<Order>(),
                        }));

                        var cancelledOrdersFacet = AggregateFacet.Create("CancelledOrders", PipelineDefinition<Order, AggregateCountResult>.Create(new IPipelineStageDefinition[] {
                            PipelineStageDefinitionBuilder.Match<Order>(o => o.OrderStatus == OrderStatus.CanceledByCaptain || o.OrderStatus == OrderStatus.CanceledByClient),
                            PipelineStageDefinitionBuilder.Count<Order>(),
                        }));

                        var pendingOrdersFacet = AggregateFacet.Create("PendingOrders", PipelineDefinition<Order, AggregateCountResult>.Create(new IPipelineStageDefinition[] {
                            PipelineStageDefinitionBuilder.Match<Order>(o => o.OrderStatus != OrderStatus.DriverDroppedOff && o.OrderStatus != OrderStatus.CanceledByCaptain && o.OrderStatus != OrderStatus.CanceledByClient),
                            PipelineStageDefinitionBuilder.Count<Order>(),
                        }));

                        var projection = Builders<BsonDocument>.Projection.Expression(e => e.GetElement("TotalOrders.TotalOrders").)

                        var projectStage = PipelineStageDefinitionBuilder.Project<BsonDocument, StatisticsViewModel>();

                        List<IPipelineStageDefinition> stages = new List<IPipelineStageDefinition>()
                        {
                            PipelineStageDefinitionBuilder.Facet(new[] { allOrdersFacet, completedOrdersFacet, cancelledOrdersFacet, pendingOrdersFacet })
                        };*/

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                List<DevicesStatisticsViewModel> clientsStatistics = await repository.Clients.AsQueryable(session)
                    .GroupBy(c => c.DeviceType)
                    .Select(g => new DevicesStatisticsViewModel { DeviceType = g.Key, Users = g.Count() })
                    .ToListAsync();

                List<DevicesStatisticsViewModel> captainsStatistics = await repository.Captains.AsQueryable(session)
                    .GroupBy(c => c.DeviceType)
                    .Select(g => new DevicesStatisticsViewModel { DeviceType = g.Key, Users = g.Count() })
                    .ToListAsync();

                List<DevicesStatisticsViewModel> employeesStatistics = await repository.Employees.AsQueryable(session)
                    .GroupBy(c => c.DeviceType)
                    .Select(g => new DevicesStatisticsViewModel { DeviceType = g.Key, Users = g.Count() })
                    .ToListAsync();

                long storesCount = await repository.Stores.CountDocumentsAsync(session, s => true);

                long branchesCount = await repository.Branches.CountDocumentsAsync(session, s => true);

                long allOrdersCount = await repository.Orders
                    .CountDocumentsAsync(session, o => o.OrderStatus != OrderStatus.UnConfirmed && o.OrderStatus != OrderStatus.NoCaptainsFound);

                List<decimal> completedOrders = await repository.Orders
                    .Find(session, o => o.OrderStatus == OrderStatus.CaptainDroppedOff)
                    .Project(o => o.NetAmount).ToListAsync();

                long completedOrdersCount = completedOrders.Count;

                decimal totalIncome = completedOrders.Sum();

                long pendingOrdersCount = await repository.Orders.CountDocumentsAsync(session, o => o.OrderStatus == OrderStatus.Confirmed
                    || o.OrderStatus == OrderStatus.AcceptedByCaptain || o.OrderStatus == OrderStatus.CaptainPickedUp);

                long cancelledOrdersCount = await repository.Orders.CountDocumentsAsync(session, o => o.OrderStatus == OrderStatus.CanceledByCaptain
                    || o.OrderStatus == OrderStatus.CanceledByClient);

                DateTime now = DateTime.UtcNow.Date;

                DateTime yearAgo = now.AddYears(-1);

                DateTime monthAgo = now.AddMonths(-1);

                DateTime weekAgo = now.AddDays(-7);

                Expression<Func<Order, OrderStatistics>> ordersProjection = o => new OrderStatistics(
                    o.NetAmount,
                    new LatLng(o.PickUpLocation.Location.Coordinates.Latitude, o.PickUpLocation.Location.Coordinates.Longitude),
                    new LatLng(o.DropOffLocation.Location.Coordinates.Latitude, o.DropOffLocation.Location.Coordinates.Longitude),
                    o.StartTime,
                    o.ConfirmationTime,
                    o.OrderStatus
                );

                List<OrderStatistics> yearAgoOrders = await repository.Orders.Find(session, o => o.OrderStatus != OrderStatus.UnConfirmed && o.StartTime >= yearAgo)
                    .Project(ordersProjection).ToListAsync();

                List<OrderStatistics> monthAgoOrders = yearAgoOrders.Where(o => o.StartTime >= monthAgo).ToList();

                List<OrderStatistics> weekAgoOrders = monthAgoOrders.Where(o => o.StartTime >= weekAgo).ToList();

                List<CaptainInfoViewModel> captains = await repository.Captains
                    .Find(c => c.AccountStatus == AccountStatus.Active
                    && c.Availability == true && c.Location != null)
                    .Project(c => new CaptainInfoViewModel(c.Id, c.Name, new LatLng(c.Location.Coordinates.Latitude, c.Location.Coordinates.Longitude))).ToListAsync();

                viewModel = new StatisticsViewModel()
                {
                    ClientsAndroidDevicesCount = DevicesStatisticsViewModel.GetDevicesCount(DeviceType.Android, clientsStatistics),
                    ClientsiOSDevicesCount = DevicesStatisticsViewModel.GetDevicesCount(DeviceType.iOS, clientsStatistics),
                    CaptainsAndroidDevicesCount = DevicesStatisticsViewModel.GetDevicesCount(DeviceType.Android, captainsStatistics),
                    CaptainsiOSDevicesCount = DevicesStatisticsViewModel.GetDevicesCount(DeviceType.iOS, captainsStatistics),
                    EmployeesAndroidDevicesCount = DevicesStatisticsViewModel.GetDevicesCount(DeviceType.Android, employeesStatistics),
                    EmployeesiOSDevicesCount = DevicesStatisticsViewModel.GetDevicesCount(DeviceType.iOS, employeesStatistics),
                    StoresCount = storesCount,
                    BranchesCount = branchesCount,
                    AllOrdersCount = allOrdersCount,
                    CompletedOrdersCount = completedOrdersCount,
                    PendingOrdersCount = pendingOrdersCount,
                    CancelledOrdersCount = cancelledOrdersCount,
                    TotalIncome = totalIncome,
                    LastWeekOrders = weekAgoOrders,
                    LastMonthOrders = monthAgoOrders,
                    LastYearOrders = yearAgoOrders,
                    Captains = captains,
                };
            }
            catch (Exception ex)
            {
                viewModel = new StatisticsViewModel();

                logger.LogWarning(LoggingEvents.ComplexQueriesRepository, ex,
                            "Error in complex queries repository, couldn't get statistics");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.ComplexQueriesRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.ComplexQueriesRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return viewModel;
        }

        public async Task<ManagerStatisticsViewModel> GetManagerStatisticsAsync(ObjectId companyId)
        {
            ManagerStatisticsViewModel viewModel;

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                long allOrdersCount = await repository.Orders
                    .CountDocumentsAsync(session, o => o.CaptainsCompanyId == companyId && o.OrderStatus != OrderStatus.UnConfirmed && o.OrderStatus != OrderStatus.NoCaptainsFound);

                List<decimal> completedOrders = await repository.Orders
                    .Find(session, o => o.CaptainsCompanyId == companyId && o.OrderStatus == OrderStatus.CaptainDroppedOff)
                    .Project(o => o.NetAmount).ToListAsync();

                long completedOrdersCount = completedOrders.Count;

                long pendingOrdersCount = await repository.Orders.CountDocumentsAsync(session, o => o.CaptainsCompanyId == companyId && (o.OrderStatus == OrderStatus.Confirmed || o.OrderStatus == OrderStatus.AcceptedByCaptain || o.OrderStatus == OrderStatus.CaptainPickedUp));

                long cancelledOrdersCount = await repository.Orders.CountDocumentsAsync(session, o => o.CaptainsCompanyId == companyId && (o.OrderStatus == OrderStatus.CanceledByCaptain || o.OrderStatus == OrderStatus.CanceledByClient));

                DateTime now = DateTime.UtcNow.Date;

                DateTime yearAgo = now.AddYears(-1);

                DateTime monthAgo = now.AddMonths(-1);

                DateTime weekAgo = now.AddDays(-7);

                Expression<Func<Order, OrderStatistics>> ordersProjection = o => new OrderStatistics(
                    o.NetAmount,
                    new LatLng(o.PickUpLocation.Location.Coordinates.Latitude, o.PickUpLocation.Location.Coordinates.Longitude),
                    new LatLng(o.DropOffLocation.Location.Coordinates.Latitude, o.DropOffLocation.Location.Coordinates.Longitude),
                    o.StartTime,
                    o.ConfirmationTime,
                    o.OrderStatus
                );

                List<OrderStatistics> yearAgoOrders = await repository.Orders.Find(session, o => o.CaptainsCompanyId == companyId && o.OrderStatus != OrderStatus.UnConfirmed && o.StartTime >= yearAgo)
                    .Project(ordersProjection).ToListAsync();

                List<OrderStatistics> monthAgoOrders = yearAgoOrders.Where(o => o.StartTime >= monthAgo).ToList();

                List<OrderStatistics> weekAgoOrders = monthAgoOrders.Where(o => o.StartTime >= weekAgo).ToList();

                List<CaptainInfoViewModel> captains = await repository.Captains
                    .Find(c => c.CompanyId == companyId && c.AccountStatus == AccountStatus.Active
                    && c.Availability == true && c.Location != null)
                    .Project(c => new CaptainInfoViewModel(c.Id, c.Name, new LatLng(c.Location.Coordinates.Latitude, c.Location.Coordinates.Longitude))).ToListAsync();

                viewModel = new ManagerStatisticsViewModel()
                {
                    AllOrdersCount = allOrdersCount,
                    CompletedOrdersCount = completedOrdersCount,
                    PendingOrdersCount = pendingOrdersCount,
                    CancelledOrdersCount = cancelledOrdersCount,
                    LastWeekOrders = weekAgoOrders,
                    LastMonthOrders = monthAgoOrders,
                    LastYearOrders = yearAgoOrders,
                    Captains = captains,
                };
            }
            catch (Exception ex)
            {
                viewModel = new ManagerStatisticsViewModel();

                logger.LogWarning(LoggingEvents.ComplexQueriesRepository, ex,
                            "Error in complex queries repository, couldn't get manager statistics");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.ComplexQueriesRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.ComplexQueriesRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return viewModel;
        }

        public async Task<TransactionsStatisticsViewModel> GetTransactionsStatisticsAsync()
        {
            TransactionsStatisticsViewModel viewModel;

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                DateTime now = DateTime.UtcNow.Date;

                DateTime yearAgo = now.AddYears(-1);

                DateTime monthAgo = now.AddMonths(-1);

                DateTime weekAgo = now.AddDays(-7);

                TransactionsStatistics captainsTransactions = new TransactionsStatistics()
                {
                    LastWeekTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = await repository.CaptainsPayments.AsQueryable(session).Where(p => p.PaymentTime >= weekAgo).SumAsync(p => p.Amount),
                        DuesSum = await repository.CaptainsDues.AsQueryable(session).Where(d => d.TimeAdded >= weekAgo).SumAsync(d => d.Amount)
                    },
                    LastMonthTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = await repository.CaptainsPayments.AsQueryable(session).Where(p => p.PaymentTime >= monthAgo).SumAsync(p => p.Amount),
                        DuesSum = await repository.CaptainsDues.AsQueryable(session).Where(d => d.TimeAdded >= monthAgo).SumAsync(d => d.Amount)
                    },
                    LastYearTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = await repository.CaptainsPayments.AsQueryable(session).Where(p => p.PaymentTime >= yearAgo).SumAsync(p => p.Amount),
                        DuesSum = await repository.CaptainsDues.AsQueryable(session).Where(d => d.TimeAdded >= yearAgo).SumAsync(d => d.Amount)
                    },
                    AllTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = await repository.CaptainsPayments.AsQueryable(session).SumAsync(p => p.Amount),
                        DuesSum = await repository.CaptainsDues.AsQueryable(session).SumAsync(d => d.Amount)
                    },
                };

                TransactionsStatistics clientsTransactions = new TransactionsStatistics()
                {
                    LastWeekTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = await repository.ClientsPayments.AsQueryable(session).Where(p => p.PaymentTime >= weekAgo).SumAsync(p => p.Amount),
                        DuesSum = await repository.ClientsDues.AsQueryable(session).Where(d => d.TimeAdded >= weekAgo).SumAsync(d => d.Amount)
                    },
                    LastMonthTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = await repository.ClientsPayments.AsQueryable(session).Where(p => p.PaymentTime >= monthAgo).SumAsync(p => p.Amount),
                        DuesSum = await repository.ClientsDues.AsQueryable(session).Where(d => d.TimeAdded >= monthAgo).SumAsync(d => d.Amount)
                    },
                    LastYearTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = await repository.ClientsPayments.AsQueryable(session).Where(p => p.PaymentTime >= yearAgo).SumAsync(p => p.Amount),
                        DuesSum = await repository.ClientsDues.AsQueryable(session).Where(d => d.TimeAdded >= yearAgo).SumAsync(d => d.Amount)
                    },
                    AllTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = await repository.ClientsPayments.AsQueryable(session).SumAsync(p => p.Amount),
                        DuesSum = await repository.ClientsDues.AsQueryable(session).SumAsync(d => d.Amount)
                    },
                };

                TransactionsStatistics storesTransactions = new TransactionsStatistics()
                {
                    LastWeekTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = await repository.StoresPayments.AsQueryable(session).Where(p => p.PaymentTime >= weekAgo).SumAsync(p => p.Amount),
                        DuesSum = await repository.StoresDues.AsQueryable(session).Where(d => d.TimeAdded >= weekAgo).SumAsync(d => d.Amount)
                    },
                    LastMonthTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = await repository.StoresPayments.AsQueryable(session).Where(p => p.PaymentTime >= monthAgo).SumAsync(p => p.Amount),
                        DuesSum = await repository.StoresDues.AsQueryable(session).Where(d => d.TimeAdded >= monthAgo).SumAsync(d => d.Amount)
                    },
                    LastYearTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = await repository.StoresPayments.AsQueryable(session).Where(p => p.PaymentTime >= yearAgo).SumAsync(p => p.Amount),
                        DuesSum = await repository.StoresDues.AsQueryable(session).Where(d => d.TimeAdded >= yearAgo).SumAsync(d => d.Amount)
                    },
                    AllTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = await repository.StoresPayments.AsQueryable(session).SumAsync(p => p.Amount),
                        DuesSum = await repository.StoresDues.AsQueryable(session).SumAsync(d => d.Amount)
                    },
                };

                TransactionsStatistics allTransactions = new TransactionsStatistics()
                {
                    LastWeekTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = captainsTransactions.LastWeekTransactions.PaymentsSum + clientsTransactions.LastWeekTransactions.PaymentsSum + storesTransactions.LastWeekTransactions.PaymentsSum,
                        DuesSum = captainsTransactions.LastWeekTransactions.DuesSum + clientsTransactions.LastWeekTransactions.DuesSum + storesTransactions.LastWeekTransactions.DuesSum,
                    },
                    LastMonthTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = captainsTransactions.LastMonthTransactions.PaymentsSum + clientsTransactions.LastMonthTransactions.PaymentsSum + storesTransactions.LastMonthTransactions.PaymentsSum,
                        DuesSum = captainsTransactions.LastMonthTransactions.DuesSum + clientsTransactions.LastMonthTransactions.DuesSum + storesTransactions.LastMonthTransactions.DuesSum,
                    },
                    LastYearTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = captainsTransactions.LastYearTransactions.PaymentsSum + clientsTransactions.LastYearTransactions.PaymentsSum + storesTransactions.LastYearTransactions.PaymentsSum,
                        DuesSum = captainsTransactions.LastYearTransactions.DuesSum + clientsTransactions.LastYearTransactions.DuesSum + storesTransactions.LastYearTransactions.DuesSum,
                    },
                    AllTransactions = new TransactionsSummary()
                    {
                        PaymentsSum = captainsTransactions.AllTransactions.PaymentsSum + clientsTransactions.AllTransactions.PaymentsSum + storesTransactions.AllTransactions.PaymentsSum,
                        DuesSum = captainsTransactions.AllTransactions.DuesSum + clientsTransactions.AllTransactions.DuesSum + storesTransactions.AllTransactions.DuesSum,
                    },
                };

                viewModel = new TransactionsStatisticsViewModel()
                {
                    CaptainsTransactions = captainsTransactions,
                    ClientsTransactions = clientsTransactions,
                    StoresTransactions = storesTransactions,
                    AllTransactions = allTransactions,
                };
            }
            catch (Exception ex)
            {
                viewModel = null;

                logger.LogWarning(LoggingEvents.ComplexQueriesRepository, ex,
                            "Error in complex queries repository, couldn't get statistics");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.ComplexQueriesRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.ComplexQueriesRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return viewModel;
        }

        public async Task<CaptainViewModel> GetCaptainAsync(FilterDefinition<Captain> filter)
        {
            try
            {
                List<IPipelineStageDefinition> stages = new List<IPipelineStageDefinition>();

                string captainCompanyIdField = new ExpressionFieldDefinition<Captain, ObjectId?>(c => c.CompanyId).RenderField();

                string companyIdField = new ExpressionFieldDefinition<Company, ObjectId>(c => c.Id).RenderField();

                string companyResultField = new ExpressionFieldDefinition<CaptainViewModel, CompanyViewModel>(c => c.Company).RenderField();

                stages.Add(PipelineStageDefinitionBuilder.Lookup<Captain, Company, BsonDocument>(repository.Database
                    .GetCollection<Company>(), captainCompanyIdField, companyIdField, @as: companyResultField));

                var options = new AggregateUnwindOptions<CaptainViewModel>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                stages.Add(PipelineStageDefinitionBuilder.Unwind<BsonDocument, CaptainViewModel>(companyResultField, options));

                string captainEmployeeIdField = new ExpressionFieldDefinition<CaptainViewModel, ObjectId?>(c => c.EmployeeId).RenderField();

                string employeeIdField = new ExpressionFieldDefinition<Employee, ObjectId>(e => e.Id).RenderField();

                string employeeResultField = new ExpressionFieldDefinition<CaptainViewModel, EmployeeViewModel>(c => c.Employee).RenderField();

                stages.Add(PipelineStageDefinitionBuilder.Lookup<CaptainViewModel, Employee, BsonDocument>(repository.Database
                    .GetCollection<Employee>(), captainEmployeeIdField, employeeIdField, @as: employeeResultField));

                stages.Add(PipelineStageDefinitionBuilder.Unwind<BsonDocument, CaptainViewModel>(employeeResultField, options));

                string captainCityIdField = new ExpressionFieldDefinition<CaptainViewModel, ObjectId>(c => c.CityId).RenderField();

                string cityIdField = new ExpressionFieldDefinition<City, ObjectId>(c => c.Id).RenderField();

                string cityResultField = new ExpressionFieldDefinition<CaptainViewModel, City>(c => c.City).RenderField();

                stages.Add(PipelineStageDefinitionBuilder.Lookup<CaptainViewModel, City, BsonDocument>(repository.Database
                    .GetCollection<City>(), captainCityIdField, cityIdField, @as: cityResultField));

                stages.Add(PipelineStageDefinitionBuilder.Unwind<BsonDocument, CaptainViewModel>(cityResultField, options));

                string captainIdField = new ExpressionFieldDefinition<CaptainViewModel, ObjectId>(c => c.Id).RenderField();

                string orderCaptainIdField = new ExpressionFieldDefinition<Order, ObjectId?>(c => c.CaptainId).RenderField();

                string ordersResultFields = new ExpressionFieldDefinition<CaptainViewModel, List<OrderInfoViewModel>>(c => c.Orders).RenderField();

                stages.Add(PipelineStageDefinitionBuilder.Lookup<CaptainViewModel, Order, CaptainViewModel>(repository.Database
                    .GetCollection<Order>(), captainIdField, orderCaptainIdField, @as: ordersResultFields));

                string supportTicketCaptainIdField = new ExpressionFieldDefinition<CaptainSupportTicket, ObjectId>(c => c.CaptainId).RenderField();

                string supportTicketsResultFields = new ExpressionFieldDefinition<CaptainViewModel, List<CaptainSupportTicketInfoViewModel>>(cs => cs.SupportTickets).RenderField();

                stages.Add(PipelineStageDefinitionBuilder.Lookup<CaptainViewModel, CaptainSupportTicket, CaptainViewModel>(repository.Database
                    .GetCollection<CaptainSupportTicket>(), captainIdField, supportTicketCaptainIdField, @as: supportTicketsResultFields));

                var dataFacet = AggregateFacet.Create("data", PipelineDefinition<Captain, CaptainViewModel>.Create(stages));

                IAggregateFluent<Captain> aggregation = repository.Database
                    .GetCollection<Captain>()
                    .Aggregate()
                    .Match(filter);

                AggregateFacetResults aggregationResult = await aggregation
                    .Facet(dataFacet)
                    .FirstOrDefaultAsync();

                CaptainViewModel captain = aggregationResult
                    .Facets.First(x => x.Name == "data")
                    .Output<CaptainViewModel>().FirstOrDefault();

                return captain;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ComplexQueriesRepository, ex,
                    "Error in complex queries repository, couldn't get captain");
            }

            return null;
        }

        public async Task<ClientViewModel> GetClientAsync(FilterDefinition<Client> filter)
        {
            try
            {
                List<IPipelineStageDefinition> stages = new List<IPipelineStageDefinition>();

                var options = new AggregateUnwindOptions<ClientViewModel>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                string clientIdField = new ExpressionFieldDefinition<ClientViewModel, ObjectId>(c => c.Id).RenderField();

                string orderClientIdField = new ExpressionFieldDefinition<Order, ObjectId>(c => c.ClientId).RenderField();

                string ordersResultFields = new ExpressionFieldDefinition<ClientViewModel, List<OrderInfoViewModel>>(c => c.Orders).RenderField();

                stages.Add(PipelineStageDefinitionBuilder.Lookup<Client, Order, ClientViewModel>(repository.Database
                    .GetCollection<Order>(), clientIdField, orderClientIdField, @as: ordersResultFields));

                string supportTicketClientIdField = new ExpressionFieldDefinition<ClientSupportTicket, ObjectId>(c => c.ClientId).RenderField();

                string supportTicketsResultFields = new ExpressionFieldDefinition<ClientViewModel, List<ClientSupportTicketInfoViewModel>>(cs => cs.SupportTickets).RenderField();

                stages.Add(PipelineStageDefinitionBuilder.Lookup<ClientViewModel, ClientSupportTicket, ClientViewModel>(repository.Database
                    .GetCollection<ClientSupportTicket>(), clientIdField, supportTicketClientIdField, @as: supportTicketsResultFields));

                var dataFacet = AggregateFacet.Create("data", PipelineDefinition<Client, ClientViewModel>.Create(stages));

                IAggregateFluent<Client> aggregation = repository.Database
                    .GetCollection<Client>()
                    .Aggregate()
                    .Match(filter);

                AggregateFacetResults aggregationResult = await aggregation
                    .Facet(dataFacet)
                    .FirstOrDefaultAsync();

                ClientViewModel client = aggregationResult
                    .Facets.First(x => x.Name == "data")
                    .Output<ClientViewModel>().FirstOrDefault();

                return client;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ComplexQueriesRepository, ex,
                    "Error in complex queries repository, couldn't get client");
            }

            return null;
        }

        public async Task<(long count, IReadOnlyList<CaptainViewModel> captains)> GetCaptainsAsync(int page, int pageSize,
            FilterDefinition<Captain> filter)
        {
            try
            {
                var countFacet = AggregateFacet.Create("count",
                    PipelineDefinition<Captain, AggregateCountResult>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Count<Captain>()
                    }));

                List<IPipelineStageDefinition> stages = new List<IPipelineStageDefinition>();

                page = page > 0 ? page : 1;
                pageSize = pageSize > 0 ? pageSize : 10;

                stages.Add(PipelineStageDefinitionBuilder.Skip<Captain>((page - 1) * pageSize));

                stages.Add(PipelineStageDefinitionBuilder.Limit<Captain>(pageSize));

                string captainCompanyIdField = new ExpressionFieldDefinition<Captain, ObjectId?>(c => c.CompanyId).RenderField();

                string companyIdField = new ExpressionFieldDefinition<Company, ObjectId>(c => c.Id).RenderField();

                string companyResultField = new ExpressionFieldDefinition<CaptainViewModel, CompanyViewModel>(c => c.Company).RenderField();

                stages.Add(PipelineStageDefinitionBuilder.Lookup<Captain, Company, BsonDocument>(repository.Database
                    .GetCollection<Company>(), captainCompanyIdField, companyIdField, @as: companyResultField));

                var options = new AggregateUnwindOptions<CaptainViewModel>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                stages.Add(PipelineStageDefinitionBuilder.Unwind<BsonDocument, CaptainViewModel>(companyResultField, options));

                string captainEmployeeIdField = new ExpressionFieldDefinition<CaptainViewModel, ObjectId?>(c => c.EmployeeId).RenderField();

                string employeeIdField = new ExpressionFieldDefinition<Employee, ObjectId>(e => e.Id).RenderField();

                string employeeResultField = new ExpressionFieldDefinition<CaptainViewModel, EmployeeViewModel>(c => c.Employee).RenderField();

                stages.Add(PipelineStageDefinitionBuilder.Lookup<CaptainViewModel, Employee, BsonDocument>(repository.Database
                    .GetCollection<Employee>(), captainEmployeeIdField, employeeIdField, @as: employeeResultField));

                stages.Add(PipelineStageDefinitionBuilder.Unwind<BsonDocument, CaptainViewModel>(employeeResultField, options));

                string captainCityIdField = new ExpressionFieldDefinition<CaptainViewModel, ObjectId>(c => c.CityId).RenderField();

                string cityIdField = new ExpressionFieldDefinition<City, ObjectId>(c => c.Id).RenderField();

                string cityResultField = new ExpressionFieldDefinition<CaptainViewModel, City>(c => c.City).RenderField();

                stages.Add(PipelineStageDefinitionBuilder.Lookup<CaptainViewModel, City, BsonDocument>(repository.Database
                    .GetCollection<City>(), captainCityIdField, cityIdField, @as: cityResultField));

                stages.Add(PipelineStageDefinitionBuilder.Unwind<BsonDocument, CaptainViewModel>(cityResultField, options));

                var dataFacet = AggregateFacet.Create("data", PipelineDefinition<Captain, CaptainViewModel>.Create(stages));

                IAggregateFluent<Captain> aggregation = repository.Database
                    .GetCollection<Captain>()
                    .Aggregate()
                    .Match(filter);

                List<AggregateFacetResults> aggregationResults = await aggregation
                    .Sort(Builders<Captain>.Sort.Descending(d => d.Id))
                    .Facet(countFacet, dataFacet)
                    .ToListAsync();

                long count = aggregationResults.First()
                    .Facets.First(x => x.Name == "count")
                    .Output<AggregateCountResult>()
                    ?.FirstOrDefault()
                    ?.Count ?? 0;

                IReadOnlyList<CaptainViewModel> documents = aggregationResults.First()
                    .Facets.First(x => x.Name == "data")
                    .Output<CaptainViewModel>();

                return (count, documents);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ComplexQueriesRepository, ex,
                    "Error in complex queries repository, couldn't get branches");
            }

            return new(0, Array.Empty<CaptainViewModel>());
        }

        public async Task<List<GeoJsonPoint<GeoJson2DGeographicCoordinates>>> GetHeatmapAsync(GeoJsonPoint<GeoJson2DGeographicCoordinates> captainLocation)
        {
            try
            {
                DateTime timeLimit = DateTime.UtcNow.Subtract(TimeSpan.FromMinutes(30));

                FilterDefinition<Order> orderStatusFilter = Builders<Order>.Filter
                    .Where(o => o.OrderStatus == OrderStatus.Confirmed || (o.OrderStatus == OrderStatus.NoCaptainsFound && o.ConfirmationTime > timeLimit));

                FilterDefinition<Order> pickUpLocationFilter = Builders<Order>
                    .Filter.NearSphere(o => o.PickUpLocation.Location, captainLocation, 30000);

                FilterDefinition<Order> ordersFilter = orderStatusFilter & pickUpLocationFilter;

                ProjectionDefinition<Order, GeoJsonPoint<GeoJson2DGeographicCoordinates>> ordersProjection = Builders<Order>
                    .Projection.Expression(o => o.PickUpLocation.Location);

                IAggregateFluent<GeoJsonPoint<GeoJson2DGeographicCoordinates>> aggregateFluent = repository.Database
                    .GetCollection<Order>()
                    .Aggregate()
                    .Match(ordersFilter)
                    .Project(ordersProjection);

                return await aggregateFluent.ToListAsync();
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ComplexQueriesRepository, ex,
                    "Error in complex queries repository, couldn't get captain new orders");
            }

            return new List<GeoJsonPoint<GeoJson2DGeographicCoordinates>>();
        }

        public async Task<(long count, IReadOnlyList<CaptainNewOrderSummary> orders)> GetCaptainNewOrdersAsync(int page, int pageSize,
            FilterDefinition<Order> filter)
        {
            try
            {
                ProjectionDefinition<Order, CaptainNewOrderSummary> projection = Builders<Order>.Projection
                    .Expression(o => new CaptainNewOrderSummary()
                    {
                        Id = o.Id,
                        CaptainId = o.CaptainId,
                        EmployeeId = o.EmployeeId,
                        SerialNumber = o.SerialNumber,
                        OrderType = o.OrderType,
                        CaptainPayment = o.CaptainPayment,
                        ProductsPrice = o.ProductsPrice,
                        NetAmount = o.NetAmount,
                        Distance = o.Distance,
                        PickUpLocation = o.PickUpLocation,
                        DropOffLocation = o.DropOffLocation,
                        CaptainLocation = o.CaptainLocation,
                        StartTime = o.StartTime,
                        ConfirmationTime = o.ConfirmationTime,
                        DropOffTime = o.DropOffTime,
                        OrderStatus = o.OrderStatus,
                        OrderDispatch = o.OrderDispatch,
                        PaymentMethod = o.PaymentMethod,
                    });

                IAggregateFluent<CaptainNewOrderSummary> aggregateFluent = repository.Database
                    .GetCollection<Order>()
                    .Aggregate()
                    .Match(filter)
                    .Project(projection);

                var countFacet = AggregateFacet.Create("count",
                    PipelineDefinition<CaptainNewOrderSummary, AggregateCountResult>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Count<CaptainNewOrderSummary>(),
                    }));

                page = page > 0 ? page : 1;
                pageSize = pageSize > 0 ? pageSize : Application.DefaultApiPageSize;

                var paginationFacet = AggregateFacet.Create("pagination", PipelineDefinition<CaptainNewOrderSummary, CaptainNewOrderSummary>
                    .Create(new List<IPipelineStageDefinition>
                    {
                        PipelineStageDefinitionBuilder.Skip<CaptainNewOrderSummary>((page - 1) * pageSize),
                        PipelineStageDefinitionBuilder.Limit<CaptainNewOrderSummary>(pageSize)
                    }));

                var sortStage = PipelineStageDefinitionBuilder.Sort(Builders<CaptainNewOrderSummary>.Sort.Descending("_id"));

                IAggregateFluent<AggregateFacetResults> finalAggregate = aggregateFluent
                    .AppendStage(sortStage)
                    .Facet(countFacet, paginationFacet);

                List<AggregateFacetResults> aggregationResults = await finalAggregate
                    .ToListAsync();

                long count = aggregationResults.First()
                    .Facets.First(x => x.Name == "count")
                    .Output<AggregateCountResult>()
                    ?.FirstOrDefault()
                    ?.Count ?? 0;

                IReadOnlyList<CaptainNewOrderSummary> documents = aggregationResults.First()
                    .Facets.First(x => x.Name == "pagination")
                    .Output<CaptainNewOrderSummary>();

                return new(count, documents);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ComplexQueriesRepository, ex,
                    "Error in complex queries repository, couldn't get captain new orders");
            }

            return new(0, Array.Empty<CaptainNewOrderSummary>());
        }

        public async Task<(long count, IReadOnlyList<OrderSummaryViewModel> orders)> GetOrdersSummaries(int page, int pageSize, string search, List<FilterDefinition<Order>> orderFilters)
        {
            try
            {
                var aggregateFluent = repository.Database
                    .GetCollection<Order>()
                    .Aggregate(new AggregateOptions() { AllowDiskUse = true });

                FilterDefinition<Order> orderFilter;

                if (orderFilters.Count > 1)
                {
                    orderFilter = Builders<Order>.Filter.And(orderFilters);
                }
                else
                {
                    orderFilter = orderFilters.First();
                }

                aggregateFluent = aggregateFluent.AppendStage(PipelineStageDefinitionBuilder.Match(orderFilter));

                string clientsCollectionName = DatabaseDocumentUtils.GetCollectionName<Client>();

                var orderClientId = new ExpressionFieldDefinition<Order, ObjectId>(o => o.ClientId);

                var clientIdField = new ExpressionFieldDefinition<Client, ObjectId>(c => c.Id);

                var clientField = new ExpressionFieldDefinition<OrderSummaryViewModel, UserAccount>(o => o.Client);

                string renderedClientField = clientField.RenderField();

                var lookUpClientsStage = PipelineStageDefinitionBuilder.Lookup<Order, BsonDocument, BsonDocument>(
                    repository.Database.GetCollection<BsonDocument>(clientsCollectionName), orderClientId.RenderField(),
                    clientIdField.RenderField(), @as: renderedClientField);

                IAggregateFluent<BsonDocument> lookUpAggregate = aggregateFluent.AppendStage(lookUpClientsStage);

                var unwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderSummaryViewModel>(renderedClientField);

                IAggregateFluent<OrderSummaryViewModel> unwindAggregate = lookUpAggregate.AppendStage(unwindStage);

                string captainsCollectionName = DatabaseDocumentUtils.GetCollectionName<Captain>();

                var orderCaptainId = new ExpressionFieldDefinition<OrderSummaryViewModel, ObjectId?>(o => o.CaptainId);

                var captainIdField = new ExpressionFieldDefinition<Captain, ObjectId>(c => c.Id);

                var captainField = new ExpressionFieldDefinition<OrderSummaryViewModel, UserAccount>(o => o.Captain);

                string renderedCaptainField = captainField.RenderField();

                var lookUpCaptainsStage = PipelineStageDefinitionBuilder.Lookup<OrderSummaryViewModel, BsonDocument, BsonDocument>(
                    repository.Database.GetCollection<BsonDocument>(captainsCollectionName), orderCaptainId.RenderField(),
                    captainIdField.RenderField(), @as: renderedCaptainField);

                var unwindOptions = new AggregateUnwindOptions<OrderSummaryViewModel>() { PreserveNullAndEmptyArrays = true };

                var unwindCaptainsStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderSummaryViewModel>(renderedCaptainField, unwindOptions);

                unwindAggregate = unwindAggregate
                    .AppendStage(lookUpCaptainsStage)
                    .AppendStage(unwindCaptainsStage);

                if (!string.IsNullOrWhiteSpace(search))
                {
                    FilterDefinition<OrderSummaryViewModel> searchOrdersFilter = Builders<OrderSummaryViewModel>.Filter
                        .Where(o => o.SerialNumber.Contains(search)
                        || o.Client.Name.Contains(search) || o.Client.MobileNumber.Contains(search)
                        || (o.Captain != null && (o.Captain.Name.Contains(search) || o.Captain.MobileNumber.Contains(search)))
                        || o.PickUpLocation.Name.Contains(search));

                    unwindAggregate = unwindAggregate.AppendStage(PipelineStageDefinitionBuilder.Match(searchOrdersFilter));
                }

                var countFacet = AggregateFacet.Create("count",
                    PipelineDefinition<OrderSummaryViewModel, AggregateCountResult>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Count<OrderSummaryViewModel>()
                    }));

                page = page > 0 ? page : 1;
                pageSize = pageSize > 0 ? pageSize : 10;

                var paginationFacet = AggregateFacet.Create("pagination", PipelineDefinition<OrderSummaryViewModel, OrderSummaryViewModel>
                    .Create(new List<IPipelineStageDefinition>
                    {
                        PipelineStageDefinitionBuilder.Skip<OrderSummaryViewModel>((page - 1) * pageSize),
                        PipelineStageDefinitionBuilder.Limit<OrderSummaryViewModel>(pageSize)
                    }));

                var finalAggregate = unwindAggregate
                    .Sort(Builders<OrderSummaryViewModel>.Sort.Descending(d => d.ConfirmationTime))
                    .Facet(countFacet, paginationFacet);

                //string json = await JsonConvertUtils.SerializeAsync(finalAggregate.Stages.Select(s => s.Render(BsonSerializer.SerializerRegistry.GetSerializer(s.InputType), BsonSerializer.SerializerRegistry).Document.ToString()));

                List<AggregateFacetResults> aggregationResults = await finalAggregate
                    .ToListAsync();

                long count = aggregationResults.First()
                    .Facets.First(x => x.Name == "count")
                    .Output<AggregateCountResult>()
                    ?.FirstOrDefault()
                    ?.Count ?? 0;

                IReadOnlyList<OrderSummaryViewModel> documents = aggregationResults.First()
                    .Facets.First(x => x.Name == "pagination")
                    .Output<OrderSummaryViewModel>();

                return new(count, documents);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ComplexQueriesRepository, ex,
                    "Error in complex queries repository, couldn't get orders summaries");
            }

            return new(0, Array.Empty<OrderSummaryViewModel>());
        }

        public async Task<OrderDetailsViewModel> GetOrderDetailsViewModel(FilterDefinition<Order> orderFilter)
        {
            try
            {
                string clientsCollectionName = DatabaseDocumentUtils.GetCollectionName<Client>();

                var orderClientId = new ExpressionFieldDefinition<Order, ObjectId>(c => c.ClientId);

                var clientId = new ExpressionFieldDefinition<Client, ObjectId>(o => o.Id);

                var clientField = new ExpressionFieldDefinition<OrderDetailsViewModel, UserProfile>(o => o.Client);

                string renderedClientField = clientField.RenderField();

                var lookUpClientStage = PipelineStageDefinitionBuilder.Lookup<Order, BsonDocument, BsonDocument>(repository.Database
                    .GetCollection<BsonDocument>(clientsCollectionName),
                    orderClientId.RenderField(), clientId.RenderField(), @as: renderedClientField);

                var options = new AggregateUnwindOptions<OrderDetailsViewModel>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindClientStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderDetailsViewModel>(renderedClientField, options);

                IAggregateFluent<OrderDetailsViewModel> aggregation = repository.Database
                    .GetCollection<Order>()
                    .Aggregate()
                    .Match(orderFilter)
                    .AppendStage(lookUpClientStage)
                    .AppendStage(unwindClientStage);

                string captainsCollectionName = DatabaseDocumentUtils.GetCollectionName<Captain>();

                var orderCaptainId = new ExpressionFieldDefinition<Order, ObjectId?>(c => c.CaptainId);

                var captainId = new ExpressionFieldDefinition<Captain, ObjectId>(o => o.Id);

                var captainField = new ExpressionFieldDefinition<OrderDetailsViewModel, Captain>(o => o.Captain).RenderField();

                var lookupCaptainStage = PipelineStageDefinitionBuilder.Lookup<OrderDetailsViewModel, BsonDocument, BsonDocument>(repository.Database
                    .GetCollection<BsonDocument>(captainsCollectionName),
                    orderCaptainId.RenderField(), captainId.RenderField(), @as: captainField);

                var unwindCaptainStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderDetailsViewModel>(captainField, options);

                aggregation = aggregation
                    .AppendStage(lookupCaptainStage)
                    .AppendStage(unwindCaptainStage);

                string employeesCollectionName = DatabaseDocumentUtils.GetCollectionName<Employee>();

                var orderEmployeeId = new ExpressionFieldDefinition<Order, ObjectId?>(o => o.EmployeeId);

                var employeeId = new ExpressionFieldDefinition<Employee, ObjectId>(e => e.Id);

                var employeeField = new ExpressionFieldDefinition<OrderDetailsViewModel, UserInfo>(o => o.Employee).RenderField();

                var lookupEmployeeStage = PipelineStageDefinitionBuilder.Lookup<OrderDetailsViewModel, BsonDocument, BsonDocument>(repository.Database
                    .GetCollection<BsonDocument>(employeesCollectionName),
                    orderEmployeeId.RenderField(), employeeId.RenderField(), @as: employeeField);

                var unwindEmployeeStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderDetailsViewModel>(employeeField, options);

                aggregation = aggregation
                    .AppendStage(lookupEmployeeStage)
                    .AppendStage(unwindEmployeeStage);

                var orderIdField = new ExpressionFieldDefinition<OrderDetailsViewModel, ObjectId>(o => o.Id).RenderField();

                var captainPaymentOrderIdField = new ExpressionFieldDefinition<CaptainPayment, ObjectId?>(o => o.OrderId);

                var captainPaymentField = new ExpressionFieldDefinition<OrderDetailsViewModel, CaptainPayment>(o => o.OrderCaptainPayment).RenderField();

                var lookupCaptainPaymentStage = PipelineStageDefinitionBuilder.Lookup<OrderDetailsViewModel, CaptainPayment, BsonDocument>(
                    repository.Database.GetCollection<CaptainPayment>(), orderIdField, captainPaymentOrderIdField.RenderField(),
                    @as: captainPaymentField);

                var unwindCaptainPaymentStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderDetailsViewModel>(captainPaymentField, options);

                aggregation = aggregation
                    .AppendStage(lookupCaptainPaymentStage)
                    .AppendStage(unwindCaptainPaymentStage);

                var captainDueOrderIdField = new ExpressionFieldDefinition<CaptainDue, ObjectId?>(o => o.OrderId);

                var captainDueField = new ExpressionFieldDefinition<OrderDetailsViewModel, CaptainDue>(o => o.OrderCaptainDue).RenderField();

                var lookupCaptainDueStage = PipelineStageDefinitionBuilder.Lookup<OrderDetailsViewModel, CaptainDue, BsonDocument>(
                    repository.Database.GetCollection<CaptainDue>(), orderIdField, captainDueOrderIdField.RenderField(),
                    @as: captainDueField);

                var unwindCaptainDueStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderDetailsViewModel>(captainDueField, options);

                aggregation = aggregation
                    .AppendStage(lookupCaptainDueStage)
                    .AppendStage(unwindCaptainDueStage);

                var captainRatingOrderIdField = new ExpressionFieldDefinition<CaptainRating, ObjectId>(o => o.OrderId);

                var captainRatingField = new ExpressionFieldDefinition<OrderDetailsViewModel, CaptainRating>(o => o.CaptainRating).RenderField();

                var lookupCaptainRatingStage = PipelineStageDefinitionBuilder.Lookup<OrderDetailsViewModel, CaptainRating, BsonDocument>(
                    repository.Database.GetCollection<CaptainRating>(), orderIdField, captainRatingOrderIdField.RenderField(),
                    @as: captainRatingField);

                var unwindCaptainRatingStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderDetailsViewModel>(captainRatingField, options);

                aggregation = aggregation
                    .AppendStage(lookupCaptainRatingStage)
                    .AppendStage(unwindCaptainRatingStage);

                var clientRatingOrderIdField = new ExpressionFieldDefinition<ClientRating, ObjectId>(o => o.OrderId);

                var clientRatingField = new ExpressionFieldDefinition<OrderDetailsViewModel, ClientRating>(o => o.ClientRating).RenderField();

                var clientRatingLookupStage = PipelineStageDefinitionBuilder.Lookup<OrderDetailsViewModel, ClientRating, BsonDocument>(
                    repository.Database.GetCollection<ClientRating>(), orderIdField, clientRatingOrderIdField.RenderField(),
                    @as: clientRatingField);

                var clientRatingUnwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderDetailsViewModel>(clientRatingField, options);

                aggregation = aggregation
                    .AppendStage(clientRatingLookupStage)
                    .AppendStage(clientRatingUnwindStage);

                var companyIdField = new ExpressionFieldDefinition<Company, ObjectId>(c => c.Id);

                var orderCompanyIdField = new ExpressionFieldDefinition<Order, ObjectId?>(o => o.CaptainsCompanyId);

                var companyResultField = new ExpressionFieldDefinition<OrderDetailsViewModel, CompanyInfoViewModel>(o => o.CaptainsCompany).RenderField();

                var companyLookupStage = PipelineStageDefinitionBuilder.Lookup<OrderDetailsViewModel, Company, BsonDocument>(
                    repository.Database.GetCollection<Company>(), orderCompanyIdField.RenderField(), companyIdField,
                    @as: companyResultField);

                var companyUnwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderDetailsViewModel>(companyResultField, options);

                aggregation = aggregation
                    .AppendStage(companyLookupStage)
                    .AppendStage(companyUnwindStage);

                var chatOrderIdField = new ExpressionFieldDefinition<OrderChat, ObjectId>(o => o.OrderId);

                var orderChatField = new ExpressionFieldDefinition<OrderDetailsViewModel, List<OrderChat>>(o => o.OrderChats).RenderField();

                var orderChatLookupStage = PipelineStageDefinitionBuilder.Lookup<OrderDetailsViewModel, OrderChat, OrderDetailsViewModel>(
                    repository.Database.GetCollection<OrderChat>(), orderIdField, chatOrderIdField.RenderField(),
                    @as: orderChatField);

                aggregation = aggregation
                    .AppendStage(orderChatLookupStage);

                //var orderCandidateCaptainsIdField = new ExpressionFieldDefinition<OrderDetailsViewModel, ObjectId>(o => o.OrderDispatch.Captains[-1].Id);

                var captainIdField = new ExpressionFieldDefinition<Captain, ObjectId>(c => c.Id).RenderField();

                var orderCandidateCaptainsField = new ExpressionFieldDefinition<OrderDetailsViewModel, List<UserInfo>>(o => o.CandidateCaptains);

                var candidateCaptainsLookupStage = PipelineStageDefinitionBuilder.Lookup<OrderDetailsViewModel, Captain, OrderDetailsViewModel>(
                    repository.Database.GetCollection<Captain>(), "OrderDispatch.Captains._id", captainIdField, orderCandidateCaptainsField);

                aggregation = aggregation.AppendStage(candidateCaptainsLookupStage);

                OrderDetailsViewModel orderDetails = await aggregation
                    .FirstOrDefaultAsync();

                return orderDetails;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ComplexQueriesRepository, ex,
                    "Error in complex queries repository, couldn't get order details");
            }

            return null;
        }

        public async Task<ManagerOrderDetailsViewModel> GetManagerOrderDetailsViewModel(FilterDefinition<Order> orderFilter)
        {
            try
            {
                string clientsCollectionName = DatabaseDocumentUtils.GetCollectionName<Client>();

                var orderClientId = new ExpressionFieldDefinition<Order, ObjectId>(c => c.ClientId);

                var clientId = new ExpressionFieldDefinition<Client, ObjectId>(o => o.Id);

                var clientField = new ExpressionFieldDefinition<ManagerOrderDetailsViewModel, UserProfile>(o => o.Client);

                string renderedClientField = clientField.RenderField();

                var lookUpClientStage = PipelineStageDefinitionBuilder.Lookup<Order, BsonDocument, BsonDocument>(repository.Database
                    .GetCollection<BsonDocument>(clientsCollectionName),
                    orderClientId.RenderField(), clientId.RenderField(), @as: renderedClientField);

                var options = new AggregateUnwindOptions<ManagerOrderDetailsViewModel>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindClientStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, ManagerOrderDetailsViewModel>(renderedClientField, options);

                IAggregateFluent<ManagerOrderDetailsViewModel> aggregation = repository.Database
                    .GetCollection<Order>()
                    .Aggregate()
                    .Match(orderFilter)
                    .AppendStage(lookUpClientStage)
                    .AppendStage(unwindClientStage);

                string captainsCollectionName = DatabaseDocumentUtils.GetCollectionName<Captain>();

                var orderCaptainId = new ExpressionFieldDefinition<Order, ObjectId?>(c => c.CaptainId);

                var captainId = new ExpressionFieldDefinition<Captain, ObjectId>(o => o.Id);

                var captainField = new ExpressionFieldDefinition<ManagerOrderDetailsViewModel, Captain>(o => o.Captain).RenderField();

                var lookupCaptainStage = PipelineStageDefinitionBuilder.Lookup<ManagerOrderDetailsViewModel, BsonDocument, BsonDocument>(repository.Database
                    .GetCollection<BsonDocument>(captainsCollectionName),
                    orderCaptainId.RenderField(), captainId.RenderField(), @as: captainField);

                var unwindCaptainStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, ManagerOrderDetailsViewModel>(captainField, options);

                aggregation = aggregation
                    .AppendStage(lookupCaptainStage)
                    .AppendStage(unwindCaptainStage);

                string employeesCollectionName = DatabaseDocumentUtils.GetCollectionName<Employee>();

                var orderEmployeeId = new ExpressionFieldDefinition<Order, ObjectId?>(o => o.EmployeeId);

                var employeeId = new ExpressionFieldDefinition<Employee, ObjectId>(e => e.Id);

                var employeeField = new ExpressionFieldDefinition<ManagerOrderDetailsViewModel, UserInfo>(o => o.Employee).RenderField();

                var lookupEmployeeStage = PipelineStageDefinitionBuilder.Lookup<ManagerOrderDetailsViewModel, BsonDocument, BsonDocument>(repository.Database
                    .GetCollection<BsonDocument>(employeesCollectionName),
                    orderEmployeeId.RenderField(), employeeId.RenderField(), @as: employeeField);

                var unwindEmployeeStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, ManagerOrderDetailsViewModel>(employeeField, options);

                aggregation = aggregation
                    .AppendStage(lookupEmployeeStage)
                    .AppendStage(unwindEmployeeStage);

                var orderIdField = new ExpressionFieldDefinition<ManagerOrderDetailsViewModel, ObjectId>(o => o.Id).RenderField();

                var captainPaymentOrderIdField = new ExpressionFieldDefinition<CaptainPayment, ObjectId?>(o => o.OrderId);

                var captainPaymentField = new ExpressionFieldDefinition<ManagerOrderDetailsViewModel, CaptainPayment>(o => o.OrderCaptainPayment).RenderField();

                var lookupCaptainPaymentStage = PipelineStageDefinitionBuilder.Lookup<ManagerOrderDetailsViewModel, CaptainPayment, BsonDocument>(
                    repository.Database.GetCollection<CaptainPayment>(), orderIdField, captainPaymentOrderIdField.RenderField(),
                    @as: captainPaymentField);

                var unwindCaptainPaymentStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, ManagerOrderDetailsViewModel>(captainPaymentField, options);

                aggregation = aggregation
                    .AppendStage(lookupCaptainPaymentStage)
                    .AppendStage(unwindCaptainPaymentStage);

                var captainDueOrderIdField = new ExpressionFieldDefinition<CaptainDue, ObjectId?>(o => o.OrderId);

                var captainDueField = new ExpressionFieldDefinition<ManagerOrderDetailsViewModel, CaptainDue>(o => o.OrderCaptainDue).RenderField();

                var lookupCaptainDueStage = PipelineStageDefinitionBuilder.Lookup<ManagerOrderDetailsViewModel, CaptainDue, BsonDocument>(
                    repository.Database.GetCollection<CaptainDue>(), orderIdField, captainDueOrderIdField.RenderField(),
                    @as: captainDueField);

                var unwindCaptainDueStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, ManagerOrderDetailsViewModel>(captainDueField, options);

                aggregation = aggregation
                    .AppendStage(lookupCaptainDueStage)
                    .AppendStage(unwindCaptainDueStage);

                var captainRatingOrderIdField = new ExpressionFieldDefinition<CaptainRating, ObjectId>(o => o.OrderId);

                var captainRatingField = new ExpressionFieldDefinition<ManagerOrderDetailsViewModel, CaptainRating>(o => o.CaptainRating).RenderField();

                var lookupCaptainRatingStage = PipelineStageDefinitionBuilder.Lookup<ManagerOrderDetailsViewModel, CaptainRating, BsonDocument>(
                    repository.Database.GetCollection<CaptainRating>(), orderIdField, captainRatingOrderIdField.RenderField(),
                    @as: captainRatingField);

                var unwindCaptainRatingStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, ManagerOrderDetailsViewModel>(captainRatingField, options);

                aggregation = aggregation
                    .AppendStage(lookupCaptainRatingStage)
                    .AppendStage(unwindCaptainRatingStage);

                var clientRatingOrderIdField = new ExpressionFieldDefinition<ClientRating, ObjectId>(o => o.OrderId);

                var clientRatingField = new ExpressionFieldDefinition<ManagerOrderDetailsViewModel, ClientRating>(o => o.ClientRating).RenderField();

                var clientRatingLookupStage = PipelineStageDefinitionBuilder.Lookup<ManagerOrderDetailsViewModel, ClientRating, BsonDocument>(
                    repository.Database.GetCollection<ClientRating>(), orderIdField, clientRatingOrderIdField.RenderField(),
                    @as: clientRatingField);

                var clientRatingUnwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, ManagerOrderDetailsViewModel>(clientRatingField, options);

                aggregation = aggregation
                    .AppendStage(clientRatingLookupStage)
                    .AppendStage(clientRatingUnwindStage);

                var companyIdField = new ExpressionFieldDefinition<Company, ObjectId>(c => c.Id);

                var orderCompanyIdField = new ExpressionFieldDefinition<Order, ObjectId?>(o => o.CaptainsCompanyId);

                var companyResultField = new ExpressionFieldDefinition<ManagerOrderDetailsViewModel, CompanyInfoViewModel>(o => o.CaptainsCompany).RenderField();

                var companyLookupStage = PipelineStageDefinitionBuilder.Lookup<ManagerOrderDetailsViewModel, Company, BsonDocument>(
                    repository.Database.GetCollection<Company>(), orderCompanyIdField.RenderField(), companyIdField,
                    @as: companyResultField);

                var companyUnwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, ManagerOrderDetailsViewModel>(companyResultField, options);

                aggregation = aggregation
                    .AppendStage(companyLookupStage)
                    .AppendStage(companyUnwindStage);

                var chatOrderIdField = new ExpressionFieldDefinition<OrderChat, ObjectId>(o => o.OrderId);

                var orderChatField = new ExpressionFieldDefinition<ManagerOrderDetailsViewModel, List<OrderChat>>(o => o.OrderChats).RenderField();

                var orderChatLookupStage = PipelineStageDefinitionBuilder.Lookup<ManagerOrderDetailsViewModel, OrderChat, ManagerOrderDetailsViewModel>(
                    repository.Database.GetCollection<OrderChat>(), orderIdField, chatOrderIdField.RenderField(),
                    @as: orderChatField);

                aggregation = aggregation
                    .AppendStage(orderChatLookupStage);

                //var orderCandidateCaptainsIdField = new ExpressionFieldDefinition<ManagerOrderDetailsViewModel, ObjectId>(o => o.OrderDispatch.Captains[-1].Id);

                var captainIdField = new ExpressionFieldDefinition<Captain, ObjectId>(c => c.Id).RenderField();

                var orderCandidateCaptainsField = new ExpressionFieldDefinition<ManagerOrderDetailsViewModel, List<UserInfo>>(o => o.CandidateCaptains);

                var candidateCaptainsLookupStage = PipelineStageDefinitionBuilder.Lookup<ManagerOrderDetailsViewModel, Captain, ManagerOrderDetailsViewModel>(
                    repository.Database.GetCollection<Captain>(), "OrderDispatch.Captains._id", captainIdField, orderCandidateCaptainsField);

                aggregation = aggregation.AppendStage(candidateCaptainsLookupStage);

                ManagerOrderDetailsViewModel orderDetails = await aggregation
                    .FirstOrDefaultAsync();

                return orderDetails;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ComplexQueriesRepository, ex,
                    "Error in complex queries repository, couldn't get order details");
            }

            return null;
        }

        public async Task<IReadOnlyList<CaptainNotification>> GetCaptainNotifications(ObjectId captainId)
        {
            try
            {
                DateTime nowLocal = DateTime.UtcNow.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier);

                FilterDefinition<CaptainNotification> captaintNotificationsFilter = Builders<CaptainNotification>
                    .Filter.Eq(cn => cn.CaptainId, captainId);

                FilterDefinition<CaptainNotification> importantNotificationsFilter = Builders<CaptainNotification>
                    .Filter.Where(cn => cn.ExpirationDate != null && cn.ExpirationDate >= nowLocal);

                FilterDefinition<CaptainNotification> normalNotificationsFilter = Builders<CaptainNotification>
                    .Filter.Eq(cn => cn.ExpirationDate, null);

                var importantNotificationsFacet = AggregateFacet.Create("important_notifications",
                    PipelineDefinition<CaptainNotification, CaptainNotification>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Match(importantNotificationsFilter)
                    }));

                var normalNotificationsFacet = AggregateFacet.Create("normal_notifications", PipelineDefinition<CaptainNotification, CaptainNotification>
                    .Create(new List<IPipelineStageDefinition>
                    {
                        PipelineStageDefinitionBuilder.Match(normalNotificationsFilter),
                        PipelineStageDefinitionBuilder.Limit<CaptainNotification>(5)
                    }));

                IAggregateFluent<AggregateFacetResults> aggregationResults = repository.Database
                    .GetCollection<CaptainNotification>()
                    .Aggregate()
                    .Match(captaintNotificationsFilter)
                    .Facet(importantNotificationsFacet, normalNotificationsFacet);

                var projectionStage = new BsonDocumentPipelineStageDefinition<AggregateFacetResults, BsonDocument>(BsonDocument.Parse("{ $project: { notifications: { $setUnion: ['$important_notifications','$normal_notifications'] } } }"));

                var unwindStage = new BsonDocumentPipelineStageDefinition<BsonDocument, BsonDocument>(BsonDocument.Parse("{ $unwind: '$notifications' }"));

                var replcaeRootStage = new BsonDocumentPipelineStageDefinition<BsonDocument, CaptainNotification>(BsonDocument.Parse("{ $replaceRoot: { newRoot: '$notifications' } }"));

                var finalResults = await aggregationResults
                    .AppendStage(projectionStage)
                    .AppendStage(unwindStage)
                    .AppendStage(replcaeRootStage)
                    .SortByDescending(cn => cn.Id)
                    .ToListAsync();

                return finalResults;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ComplexQueriesRepository, ex,
                    "Error in complex queries repository, couldn't get captain notifications");
            }

            return Array.Empty<CaptainNotification>();
        }

        public async Task<IReadOnlyList<ClientNotification>> GetClientNotifications(ObjectId clientId)
        {
            try
            {
                DateTime nowLocal = DateTime.UtcNow.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier);

                FilterDefinition<ClientNotification> clientNotificationsFilter = Builders<ClientNotification>
                    .Filter.Eq(cn => cn.ClientId, clientId);

                FilterDefinition<ClientNotification> importantNotificationsFilter = Builders<ClientNotification>
                    .Filter.Where(cn => cn.ExpirationDate != null && cn.ExpirationDate >= nowLocal);

                FilterDefinition<ClientNotification> normalNotificationsFilter = Builders<ClientNotification>
                    .Filter.Eq(cn => cn.ExpirationDate, null);

                var importantNotificationsFacet = AggregateFacet.Create("important_notifications",
                    PipelineDefinition<ClientNotification, ClientNotification>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Match(importantNotificationsFilter)
                    }));

                var normalNotificationsFacet = AggregateFacet.Create("normal_notifications", PipelineDefinition<ClientNotification, ClientNotification>
                    .Create(new List<IPipelineStageDefinition>
                    {
                        PipelineStageDefinitionBuilder.Match(normalNotificationsFilter),
                        PipelineStageDefinitionBuilder.Limit<ClientNotification>(5)
                    }));

                IAggregateFluent<AggregateFacetResults> aggregationResults = repository.Database
                    .GetCollection<ClientNotification>()
                    .Aggregate()
                    .Match(clientNotificationsFilter)
                    .Facet(importantNotificationsFacet, normalNotificationsFacet);

                var projectionStage = new BsonDocumentPipelineStageDefinition<AggregateFacetResults, BsonDocument>(BsonDocument.Parse("{ $project: { notifications: { $setUnion: ['$important_notifications','$normal_notifications'] } } }"));

                var unwindStage = new BsonDocumentPipelineStageDefinition<BsonDocument, BsonDocument>(BsonDocument.Parse("{ $unwind: '$notifications' }"));

                var replaceRootStage = new BsonDocumentPipelineStageDefinition<BsonDocument, ClientNotification>(BsonDocument.Parse("{ $replaceRoot: { newRoot: '$notifications' } }"));

                var finalResults = await aggregationResults
                    .AppendStage(projectionStage)
                    .AppendStage(unwindStage)
                    .AppendStage(replaceRootStage)
                    .SortByDescending(cn => cn.Id)
                    .ToListAsync();

                return finalResults;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ComplexQueriesRepository, ex,
                    "Error in complex queries repository, couldn't get client notifications");
            }

            return Array.Empty<ClientNotification>();
        }
    }
}
