using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins.TechnicalSupport;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Shared.TechnicalSupport;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class SupportChatsRepository : ISupportChatsRepository
    {
        private readonly MongoDatabaseRepository repository;
        private readonly ILogger<SupportChatsRepository> logger;

        public SupportChatsRepository(IOptions<MongoConnectionSettings> settings, ILogger<SupportChatsRepository> logger)
        {
            this.logger = logger;

            repository = new MongoDatabaseRepository(settingsOptions: settings, logger: logger);
        }

        public async Task<TechnicalSupportStatisticsViewModel> GetTechnicalSupportStatistics(bool getClientsUnrepliedCount, bool getCaptainsUnrepliedCount, bool getEmployeesUnrepliedCount)
        {
            try
            {
                string projection = "{ $project: { \"_id\": 1, \"LastMessage\": { $last: \"$Messages\" } } }";

                FilterDefinition<SupportTicketCountSummary> lastMessageFilter = Builders<SupportTicketCountSummary>
                    .Filter.Where(st => st.LastMessage != null && st.LastMessage.AccountType != SupportChatAccountType.Admin);

                long? clientsUnrepliedCount, captainsUnrepliedCount, employeesUnrepliedCount;

                if (getClientsUnrepliedCount)
                {
                    PipelineStageDefinition<ClientSupportTicket, SupportTicketCountSummary> clientsTicketsProjection = new BsonDocumentPipelineStageDefinition<ClientSupportTicket, SupportTicketCountSummary>(
                        BsonDocument.Parse(projection
                        )
                        );

                    AggregateCountResult clientsTicketsCount = await repository.ClientsSupportTickets
                        .Aggregate()
                        .Match(c => c.Status == SupportTicketStatus.Processing)
                        .AppendStage(clientsTicketsProjection)
                        .Match(lastMessageFilter)
                        .Count()
                        .FirstOrDefaultAsync();

                    clientsUnrepliedCount = clientsTicketsCount?.Count;
                }
                else
                {
                    clientsUnrepliedCount = null;
                }

                if (getCaptainsUnrepliedCount)
                {
                    PipelineStageDefinition<CaptainSupportTicket, SupportTicketCountSummary> captainsTicketsProjection = new BsonDocumentPipelineStageDefinition<CaptainSupportTicket, SupportTicketCountSummary>(
                        BsonDocument.Parse(projection
                        )
                        );

                    AggregateCountResult captainsTicketsCount = await repository.CaptainsSupportTickets
                        .Aggregate()
                        .Match(c => c.Status == SupportTicketStatus.Processing)
                        .AppendStage(captainsTicketsProjection)
                        .Match(lastMessageFilter)
                        .Count()
                        .FirstOrDefaultAsync();

                    captainsUnrepliedCount = captainsTicketsCount?.Count;

                }
                else
                {
                    captainsUnrepliedCount = null;
                }

                if (getEmployeesUnrepliedCount)
                {
                    PipelineStageDefinition<EmployeeSupportChat, SupportTicketCountSummary> employeesTicketsProjection = new BsonDocumentPipelineStageDefinition<EmployeeSupportChat, SupportTicketCountSummary>(
                        BsonDocument.Parse(projection
                        )
                        );

                    AggregateCountResult employeesTicketsCount = await repository.EmployeesSupportChats
                        .Aggregate()
                        .AppendStage(employeesTicketsProjection)
                        .Match(lastMessageFilter)
                        .Count()
                        .FirstOrDefaultAsync();

                    employeesUnrepliedCount = employeesTicketsCount?.Count;
                }
                else
                {
                    employeesUnrepliedCount = null;
                }

                TechnicalSupportStatisticsViewModel model = new TechnicalSupportStatisticsViewModel()
                {
                    ClientsUnrepliedCount = clientsUnrepliedCount,
                    CaptainsUnrepliedCount = captainsUnrepliedCount,
                    EmployeesUnrepliedCount = employeesUnrepliedCount
                };

                return model;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SupportChatsRepository, ex,
                    "Error in support chat repository, couldn't get technical support statistics");
            }

            return null;
        }

        public async Task<SupportChatViewModel> GetCaptainSupportChat(ObjectId supportTicketId)
        {
            try
            {
                FilterDefinition<CaptainSupportTicket> captainFilter = Builders<CaptainSupportTicket>
                    .Filter.Where(cs => cs.Id == supportTicketId);

                var aggregateFluent = repository.Database
                    .GetCollection<CaptainSupportTicket>()
                    .Aggregate()
                    .Match(captainFilter);

                string captainsCollectionName = DatabaseDocumentUtils.GetCollectionName<Captain>();

                var chatCaptainId = new ExpressionFieldDefinition<CaptainSupportTicket, ObjectId>(c => c.CaptainId);

                var captainIdField = new ExpressionFieldDefinition<Captain, ObjectId>(c => c.Id);

                string captainField = new ExpressionFieldDefinition<SupportChatViewModel, UserInfo>(o => o.User).RenderField();

                var captainLookUpStage = PipelineStageDefinitionBuilder.Lookup<CaptainSupportTicket, BsonDocument, BsonDocument>(
                    repository.Database.GetCollection<BsonDocument>(captainsCollectionName), chatCaptainId.RenderField(),
                    captainIdField.RenderField(), @as: captainField);

                IAggregateFluent<BsonDocument> lookUpAggregate = aggregateFluent.AppendStage(captainLookUpStage);

                var unwindOptions = new AggregateUnwindOptions<SupportChatViewModel>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, SupportChatViewModel>(captainField, unwindOptions);

                IAggregateFluent<SupportChatViewModel> unwindAggregate = lookUpAggregate.AppendStage(unwindStage);

                SupportChatViewModel supportChat = await unwindAggregate.FirstOrDefaultAsync();

                return supportChat;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SupportChatsRepository, ex,
                    "Error in support chat repository, couldn't get captain support chat");
            }

            return null;
        }

        public async Task<SupportChatViewModel> GetClientSupportChat(ObjectId supportTicketId)
        {
            try
            {
                FilterDefinition<ClientSupportTicket> clientFilter = Builders<ClientSupportTicket>
                    .Filter.Where(cs => cs.Id == supportTicketId);

                var aggregateFluent = repository.Database
                    .GetCollection<ClientSupportTicket>()
                    .Aggregate()
                    .Match(clientFilter);

                string clientsCollectionName = DatabaseDocumentUtils.GetCollectionName<Client>();

                var chatClientId = new ExpressionFieldDefinition<ClientSupportTicket, ObjectId>(c => c.ClientId);

                var clientIdField = new ExpressionFieldDefinition<Client, ObjectId>(c => c.Id);

                string clientField = new ExpressionFieldDefinition<SupportChatViewModel, UserInfo>(o => o.User).RenderField();

                var clientLookUpStage = PipelineStageDefinitionBuilder.Lookup<ClientSupportTicket, BsonDocument, BsonDocument>(
                    repository.Database.GetCollection<BsonDocument>(clientsCollectionName), chatClientId.RenderField(),
                    clientIdField.RenderField(), @as: clientField);

                IAggregateFluent<BsonDocument> lookUpAggregate = aggregateFluent.AppendStage(clientLookUpStage);

                var unwindOptions = new AggregateUnwindOptions<SupportChatViewModel>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, SupportChatViewModel>(clientField, unwindOptions);

                IAggregateFluent<SupportChatViewModel> unwindAggregate = lookUpAggregate.AppendStage(unwindStage);

                SupportChatViewModel supportChat = await unwindAggregate.FirstOrDefaultAsync();

                return supportChat;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SupportChatsRepository, ex,
                    "Error in support chat repository, couldn't get client support chat");
            }

            return null;
        }

        public async Task<SupportChatViewModel> GetEmployeeSupportChat(ObjectId employeeId)
        {
            try
            {
                FilterDefinition<EmployeeSupportChat> employeeFilter = Builders<EmployeeSupportChat>
                    .Filter.Eq(cs => cs.EmployeeId, employeeId);

                var aggregateFluent = repository.Database
                    .GetCollection<EmployeeSupportChat>()
                    .Aggregate()
                    .Match(employeeFilter);

                string employeesCollectionName = DatabaseDocumentUtils.GetCollectionName<Employee>();

                var chatEmployeeId = new ExpressionFieldDefinition<EmployeeSupportChat, ObjectId>(es => es.EmployeeId);

                var employeeIdField = new ExpressionFieldDefinition<Employee, ObjectId>(e => e.Id);

                string employeeField = new ExpressionFieldDefinition<SupportChatViewModel, UserInfo>(o => o.User).RenderField();

                var employeeLookUpStage = PipelineStageDefinitionBuilder.Lookup<EmployeeSupportChat, BsonDocument, BsonDocument>(
                    repository.Database.GetCollection<BsonDocument>(employeesCollectionName), chatEmployeeId.RenderField(),
                    employeeIdField.RenderField(), @as: employeeField);

                IAggregateFluent<BsonDocument> lookUpAggregate = aggregateFluent.AppendStage(employeeLookUpStage);

                var unwindOptions = new AggregateUnwindOptions<SupportChatViewModel>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, SupportChatViewModel>(employeeField, unwindOptions);

                IAggregateFluent<SupportChatViewModel> unwindAggregate = lookUpAggregate.AppendStage(unwindStage);

                SupportChatViewModel supportChat = await unwindAggregate.FirstOrDefaultAsync();

                return supportChat;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SupportChatsRepository, ex,
                    "Error in support chat repository, couldn't get employee support chat");
            }

            return null;
        }

        public async Task<(long count, IReadOnlyList<SupportChatViewModel> supportChat)> GetCaptainsSupportTickets(int page, int pageSize,
            string ticketsStatus, string search, string captainId)
        {
            try
            {
                FilterDefinition<CaptainSupportTicket> supportTicketsFilter;

                switch (ticketsStatus)
                {
                    case "processing":
                        supportTicketsFilter = Builders<CaptainSupportTicket>.Filter
                            .Where(cs => cs.Status == SupportTicketStatus.Processing);
                        break;
                    case "processed":
                        supportTicketsFilter = Builders<CaptainSupportTicket>.Filter
                            .Where(cs => cs.Status == SupportTicketStatus.Processed);
                        break;
                    default:
                        supportTicketsFilter = Builders<CaptainSupportTicket>.Filter.Empty;
                        break;
                }

                if (!string.IsNullOrWhiteSpace(captainId))
                {
                    ObjectId captainObjectId = new ObjectId(captainId);

                    Expression<Func<CaptainSupportTicket, bool>> clientFilter = cs => cs.CaptainId == captainObjectId;

                    supportTicketsFilter = supportTicketsFilter & clientFilter;
                }

                ProjectionDefinition<CaptainSupportTicket, CaptainSupportTicket> excludeMessages = Builders<CaptainSupportTicket>
                    .Projection.Exclude(cs => cs.Messages);

                var aggregateFluent = repository.Database
                    .GetCollection<CaptainSupportTicket>()
                    .Aggregate()
                    .Match(supportTicketsFilter);

                string captainsCollectionName = DatabaseDocumentUtils.GetCollectionName<Captain>();

                var chatCaptainId = new ExpressionFieldDefinition<CaptainSupportTicket, ObjectId>(c => c.CaptainId);

                var captainIdField = new ExpressionFieldDefinition<Captain, ObjectId>(c => c.Id);

                string captainField = new ExpressionFieldDefinition<SupportChatViewModel, UserInfo>(o => o.User).RenderField();

                var captainLookUpStage = PipelineStageDefinitionBuilder.Lookup<CaptainSupportTicket, BsonDocument, BsonDocument>(
                    repository.Database.GetCollection<BsonDocument>(captainsCollectionName), chatCaptainId.RenderField(),
                    captainIdField.RenderField(), @as: captainField);

                IAggregateFluent<BsonDocument> lookUpAggregate = aggregateFluent.AppendStage(captainLookUpStage);

                var unwindOptions = new AggregateUnwindOptions<SupportChatViewModel>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, SupportChatViewModel>(captainField, unwindOptions);

                IAggregateFluent<SupportChatViewModel> unwindAggregate = lookUpAggregate.AppendStage(unwindStage);

                if (!string.IsNullOrWhiteSpace(search))
                {
                    Expression<Func<SupportChatViewModel, bool>> filter = cc => cc.SerialNumber.Contains(search)
                        || cc.User.Name.Contains(search) || cc.User.MobileNumber.Contains(search);

                    unwindAggregate = unwindAggregate.AppendStage(PipelineStageDefinitionBuilder.Match(filter));
                }

                var countFacet = AggregateFacet.Create("count",
                    PipelineDefinition<SupportChatViewModel, AggregateCountResult>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Count<SupportChatViewModel>()
                    }));

                page = page > 0 ? page : 1;
                pageSize = pageSize > 0 ? pageSize : 10;

                var paginationFacet = AggregateFacet.Create("pagination", PipelineDefinition<SupportChatViewModel, SupportChatViewModel>
                    .Create(new List<IPipelineStageDefinition>
                    {
                        PipelineStageDefinitionBuilder.Skip<SupportChatViewModel>((page - 1) * pageSize),
                        PipelineStageDefinitionBuilder.Limit<SupportChatViewModel>(pageSize)
                    }));

                List<AggregateFacetResults> aggregationResults = await unwindAggregate
                    .Sort(Builders<SupportChatViewModel>.Sort.Descending(d => d.UpdatedAt))
                    .Facet(countFacet, paginationFacet)
                    .ToListAsync();

                long count = aggregationResults.First()
                    .Facets.First(x => x.Name == "count")
                    .Output<AggregateCountResult>()
                    ?.FirstOrDefault()
                    ?.Count ?? 0;

                IReadOnlyList<SupportChatViewModel> documents = aggregationResults.First()
                    .Facets.First(x => x.Name == "pagination")
                    .Output<SupportChatViewModel>();

                return new(count, documents);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SupportChatsRepository, ex,
                    "Error in support chat repository, couldn't get captains support chats");
            }

            return new(0, Array.Empty<SupportChatViewModel>());
        }

        public async Task<(long count, IReadOnlyList<SupportChatViewModel> supportChat)> GetClientsSupportTickets(int page, int pageSize,
             string ticketsStatus, string search, string clientId)
        {
            try
            {
                FilterDefinition<ClientSupportTicket> supportTicketsFilter;

                switch (ticketsStatus)
                {
                    case "processing":
                        supportTicketsFilter = Builders<ClientSupportTicket>.Filter
                            .Where(cs => cs.Status == SupportTicketStatus.Processing);
                        break;
                    case "processed":
                        supportTicketsFilter = Builders<ClientSupportTicket>.Filter
                            .Where(cs => cs.Status == SupportTicketStatus.Processed);
                        break;
                    default:
                        supportTicketsFilter = Builders<ClientSupportTicket>.Filter.Empty;
                        break;
                }

                if (!string.IsNullOrWhiteSpace(clientId))
                {
                    ObjectId clientObjectId = new ObjectId(clientId);

                    Expression<Func<ClientSupportTicket, bool>> clientFilter = cs => cs.ClientId == clientObjectId;

                    supportTicketsFilter = supportTicketsFilter & clientFilter;
                }

                ProjectionDefinition<ClientSupportTicket, ClientSupportTicket> excludeMessages = Builders<ClientSupportTicket>
                    .Projection.Exclude(cs => cs.Messages);

                var aggregateFluent = repository.Database
                    .GetCollection<ClientSupportTicket>()
                    .Aggregate()
                    .Match(supportTicketsFilter);

                string clientsCollectionName = DatabaseDocumentUtils.GetCollectionName<Client>();

                var chatClientId = new ExpressionFieldDefinition<ClientSupportTicket, ObjectId>(c => c.ClientId);

                var clientIdField = new ExpressionFieldDefinition<Client, ObjectId>(c => c.Id);

                string clientField = new ExpressionFieldDefinition<SupportChatViewModel, UserInfo>(o => o.User).RenderField();

                var clientLookUpStage = PipelineStageDefinitionBuilder.Lookup<ClientSupportTicket, BsonDocument, BsonDocument>(
                    repository.Database.GetCollection<BsonDocument>(clientsCollectionName), chatClientId.RenderField(),
                    clientIdField.RenderField(), @as: clientField);

                IAggregateFluent<BsonDocument> lookUpAggregate = aggregateFluent.AppendStage(clientLookUpStage);

                var unwindOptions = new AggregateUnwindOptions<SupportChatViewModel>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, SupportChatViewModel>(clientField, unwindOptions);

                IAggregateFluent<SupportChatViewModel> unwindAggregate = lookUpAggregate.AppendStage(unwindStage);

                if (!string.IsNullOrWhiteSpace(search))
                {
                    Expression<Func<SupportChatViewModel, bool>> filter = cc => cc.SerialNumber.Contains(search)
                        || cc.User.Name.Contains(search) || cc.User.MobileNumber.Contains(search);

                    unwindAggregate = unwindAggregate.AppendStage(PipelineStageDefinitionBuilder.Match(filter));
                }

                var countFacet = AggregateFacet.Create("count",
                    PipelineDefinition<SupportChatViewModel, AggregateCountResult>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Count<SupportChatViewModel>()
                    }));

                page = page > 0 ? page : 1;
                pageSize = pageSize > 0 ? pageSize : 10;

                var paginationFacet = AggregateFacet.Create("pagination", PipelineDefinition<SupportChatViewModel, SupportChatViewModel>
                    .Create(new List<IPipelineStageDefinition>
                    {
                        PipelineStageDefinitionBuilder.Skip<SupportChatViewModel>((page - 1) * pageSize),
                        PipelineStageDefinitionBuilder.Limit<SupportChatViewModel>(pageSize)
                    }));

                List<AggregateFacetResults> aggregationResults = await unwindAggregate
                    .Sort(Builders<SupportChatViewModel>.Sort.Descending(d => d.UpdatedAt))
                    .Facet(countFacet, paginationFacet)
                    .ToListAsync();

                long count = aggregationResults.First()
                    .Facets.First(x => x.Name == "count")
                    .Output<AggregateCountResult>()
                    ?.FirstOrDefault()
                    ?.Count ?? 0;

                IReadOnlyList<SupportChatViewModel> documents = aggregationResults.First()
                    .Facets.First(x => x.Name == "pagination")
                    .Output<SupportChatViewModel>();

                return new(count, documents);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SupportChatsRepository, ex,
                    "Error in support chat repository, couldn't get clients support chats");
            }

            return new(0, Array.Empty<SupportChatViewModel>());
        }

        public async Task<(long count, IReadOnlyList<SupportChatViewModel> supportChat)> GetEmployeesChats(int page, int pageSize,
             string search)
        {
            try
            {
                FilterDefinition<EmployeeSupportChat> nonEmptyChats = Builders<EmployeeSupportChat>
                    .Filter.Where(cs => cs.Messages.Count > 0);

                ProjectionDefinition<EmployeeSupportChat, EmployeeSupportChat> excludeMessages = Builders<EmployeeSupportChat>
                    .Projection.Exclude(es => es.Messages);

                var aggregateFluent = repository.Database
                    .GetCollection<EmployeeSupportChat>()
                    .Aggregate()
                    .Match(nonEmptyChats);

                string employeesCollectionName = DatabaseDocumentUtils.GetCollectionName<Employee>();

                var chatEmployeeId = new ExpressionFieldDefinition<EmployeeSupportChat, ObjectId>(es => es.EmployeeId);

                var employeeId = new ExpressionFieldDefinition<Employee, ObjectId>(e => e.Id);

                string employeeField = new ExpressionFieldDefinition<SupportChatViewModel, UserInfo>(sc => sc.User).RenderField();

                var employeeLookUpStage = PipelineStageDefinitionBuilder.Lookup<EmployeeSupportChat, BsonDocument, BsonDocument>(
                    repository.Database.GetCollection<BsonDocument>(employeesCollectionName), chatEmployeeId.RenderField(),
                    employeeId.RenderField(), @as: employeeField);

                IAggregateFluent<BsonDocument> lookUpAggregate = aggregateFluent.AppendStage(employeeLookUpStage);

                var unwindOptions = new AggregateUnwindOptions<SupportChatViewModel>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, SupportChatViewModel>(employeeField, unwindOptions);

                IAggregateFluent<SupportChatViewModel> unwindAggregate = lookUpAggregate.AppendStage(unwindStage);

                if (!string.IsNullOrWhiteSpace(search))
                {
                    Expression<Func<SupportChatViewModel, bool>> filter = cc => cc.User.Name.Contains(search)
                        || cc.User.MobileNumber.Contains(search);

                    unwindAggregate = unwindAggregate.AppendStage(PipelineStageDefinitionBuilder.Match(filter));
                }

                var countFacet = AggregateFacet.Create("count",
                    PipelineDefinition<SupportChatViewModel, AggregateCountResult>.Create(new[]
                    {
                        PipelineStageDefinitionBuilder.Count<SupportChatViewModel>()
                    }));

                page = page > 0 ? page : 1;
                pageSize = pageSize > 0 ? pageSize : 10;

                var paginationFacet = AggregateFacet.Create("pagination", PipelineDefinition<SupportChatViewModel, SupportChatViewModel>
                    .Create(new List<IPipelineStageDefinition>
                    {
                        PipelineStageDefinitionBuilder.Skip<SupportChatViewModel>((page - 1) * pageSize),
                        PipelineStageDefinitionBuilder.Limit<SupportChatViewModel>(pageSize)
                    }));

                List<AggregateFacetResults> aggregationResults = await unwindAggregate
                    .Sort(Builders<SupportChatViewModel>.Sort.Descending(d => d.UpdatedAt))
                    .Facet(countFacet, paginationFacet)
                    .ToListAsync();

                long count = aggregationResults.First()
                    .Facets.First(x => x.Name == "count")
                    .Output<AggregateCountResult>()
                    ?.FirstOrDefault()
                    ?.Count ?? 0;

                IReadOnlyList<SupportChatViewModel> documents = aggregationResults.First()
                    .Facets.First(x => x.Name == "pagination")
                    .Output<SupportChatViewModel>();

                return new(count, documents);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SupportChatsRepository, ex,
                    "Error in support chat repository, couldn't get employees support chats");
            }

            return new(0, Array.Empty<SupportChatViewModel>());
        }
    }
}
