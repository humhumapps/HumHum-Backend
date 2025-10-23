using HumHum.Backend.ApiModels.Clients.Orders;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class ClientsAccountsService : IClientsAccountsService
    {
        private readonly MongoDatabaseRepository repository;
        private readonly ILogger<ClientsAccountsService> logger;

        public ClientsAccountsService(IOptions<MongoConnectionSettings> settings, ILogger<ClientsAccountsService> logger)
        {
            this.logger = logger;

            repository = new MongoDatabaseRepository(settingsOptions: settings, logger: logger);
        }

        public async Task<ClientWithOrders> GetClientWithTodayOrders(ObjectId uid)
        {
            try
            {
                FilterDefinition<Client> clientFilter = Builders<Client>.Filter.Eq(c => c.Uid, uid);

                var clientId = new ExpressionFieldDefinition<Client, ObjectId>(c => c.Id);

                var orderClientId = new ExpressionFieldDefinition<Order, ObjectId>(o => o.ClientId);

                Expression<Func<ClientWithOrders, List<OrderWithOffer>>> ordersResultField = c => c.Orders;

                var let = new BsonDocument(new Dictionary<string, object>
                {
                    { "orderClientId", "$_id" },
                });

                DateTime utcNow = DateTime.UtcNow;

                DateTime beforeTwnetyFourHours = utcNow - TimeSpan.FromHours(24);
                DateTime.SpecifyKind(beforeTwnetyFourHours, DateTimeKind.Utc);

                string from = beforeTwnetyFourHours.ToString("o", CultureInfo.InvariantCulture);
                string to = utcNow.ToString("o", CultureInfo.InvariantCulture);

                /*                string renderedMatchStage = $$"""{ $match: { $expr: { $and: [ { $ne: [ "$Offer", null ] }, { $gte: [ "$ConfirmationTime", ISODate("{{from}}") ] }, { $lte: [ "$ConfirmationTime", ISODate("{{to}}") ] }, { $or: [ { $ne: [ "$OrderStatus", 0 ] }, { $ne: [ "$OrderStatus", 0 ] } ] },  ] } } }""";*/

/*                FilterDefinition<Order> ordersFilter = Builders<Order>.Filter.Where(o => o.Offer != null && o.ConfirmationTime >= beforeTwnetyFourHours
                    && o.ConfirmationTime <= utcNow && o.OrderStatus != OrderStatus.UnConfirmed && o.OrderStatus != OrderStatus.NoCaptainsFound && o.OrderStatus != OrderStatus.CanceledByCaptain && !(o.OrderStatus == OrderStatus.CanceledByClient && o.CaptainId == null));

                string renderedOrdersFilter = ordersFilter.RenderDefinition();

                string renderedMatchStage = $$"""{ $match: {{renderedOrdersFilter}}}""";*/

                //string renderedMatchStage = $"{{ $match: {{ $expr: {{ $and : [ {{ $eq: [ \"$ClientId\", \"$$orderClientId\" ] }}, {{ $ne: [ ] }}, {{ \"$Offer\" : {{ $ne : null }} }}, {{ \"$ConfirmationTime\" : {{ $gte : ISODate(\"{from}\"), $lte : ISODate(\"{to}\") }} }}, {{ \"$OrderStatus\" : {{ $ne : 0 }} }}, {{ \"$OrderStatus\" : {{ $ne : 7 }} }}, {{ \"$OrderStatus\" : {{ $ne : 6 }} }}, {{ $nor : [{{ \"$OrderStatus\" : 5, \"$CaptainId\" : null }}] }}] }} }} }}";

                string renderedMatchStage = $"{{ $match: {{ $expr: {{ $and : [ {{ $eq: [ \"$ClientId\", \"$$orderClientId\" ] }}, {{ $ne: [ \"$Offer\", null ] }}, {{ $gte: [ \"$ConfirmationTime\", ISODate(\"{from}\")  ] }}, {{ $lte: [ \"$ConfirmationTime\", ISODate(\"{to}\")] }}, {{ $ne: [\"$OrderStatus\", 0] }}, {{ $ne: [ \"$OrderStatus\", 6 ] }}, {{ $ne: [ \"$OrderStatus\", 7 ] }}, {{ $not: [ {{ $and: [ {{ $eq: [ \"$OrderStatus\", 5 ] }}, {{ $eq: [ \"$CaptainId\", null ] }} ] }} ] }} ] }} }} }}";

                PipelineDefinition<Order, OrderWithOffer> lookupPipeline = PipelineDefinition<Order, OrderWithOffer>.Create(
                    new BsonDocument[] {
                        BsonDocument.Parse(renderedMatchStage)
                    }
                );

                var aggregateFluent = repository.Clients
                    .Aggregate()
                    .Match(clientFilter)
                    .Lookup(repository.Orders, let, lookupPipeline, ordersResultField);

                return await aggregateFluent.FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ClientsAccountsService, ex,
                    "Error in clients accounts service, couldn't get client with today orders");
            }

            return null;
        }

        public async Task<DatabaseOperationResult> DeleteAccountAsync(Client client, DeletionReason deletionReason)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                RecycleBin recycleBin = new RecycleBin()
                {
                    DeletedDocumentId = client.Id,
                    DeletedDocument = client.ToBsonDocument(),
                    DocumentType = RecycleBin.ClientType,
                    DeletionReason = deletionReason,
                    DeletionTime = DateTime.UtcNow
                };

                await repository.RecycleBin.InsertOneAsync(session, recycleBin);

                FilterDefinition<Client> clientFilter = Builders<Client>.Filter.Eq(c => c.Uid, client.Uid);

                /*                UpdateDefinition<Client> clientUpdate = Builders<Client>.Update
                                    .Set(c => c.Password, null)
                                    .Set(c => c.Name, null)
                                    .Set(c => c.MobileNumber, null)
                                    .Set(c => c.Email, null)
                                    .Set(c => c.SavedAddresses, new List<SavedAddress>())
                                    .Set(c => c.ProfilePhoto, null)
                                    .Set(c => c.Uid, null)
                                    .Set(c => c.Token, null);*/

                DeleteResult deleteClientResult = await repository.Clients.DeleteOneAsync(session, clientFilter);

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = deleteClientResult.IsModified();
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.ClientsAccountsService, ex,
                    "Error in clients accounts service, couldn't delete client account");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.ClientsAccountsService, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.ClientsAccountsService, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }
    }
}
