using HumHum.Backend.ApiModels.Captains.Orders;
using HumHum.Backend.ApiModels.Clients.Orders;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.ViewModels.Admins.Orders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.GeoJsonObjectModel;
using MongoDB.Driver.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class OrdersTransactionalRepository : IOrdersTransactionalRepository
    {
        private readonly ILogger<OrdersTransactionalRepository> logger;
        private readonly MongoDatabaseRepository repository;

        public OrdersTransactionalRepository(IOptions<MongoConnectionSettings> settings, ILogger<OrdersTransactionalRepository> logger)
        {
            this.logger = logger;

            repository = new MongoDatabaseRepository(settingsOptions: settings, logger: logger);
        }

        public async Task<DatabaseOperationResult> ConfirmOrder(Order order, ConfirmOrderModel model)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();
            string influencer = "";
            IClientSessionHandle session = null;
            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                ObjectId orderId = new ObjectId(model.OrderId);

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Where(o => o.Id == orderId && o.ClientId == order.ClientId
                    && o.OrderStatus == OrderStatus.UnConfirmed);

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.Products, model.Products)
                    .Set(o => o.Note, model.Note)
                    .Set(o => o.ConfirmationTime, DateTime.UtcNow)
                    .Set(o => o.OrderStatus, OrderStatus.Confirmed);

                UpdateResult updateOrderResult = await repository.Orders.UpdateOneAsync(session, orderFilter, orderUpdate);

                FilterDefinition<Client> clientFilter = Builders<Client>.Filter.Eq(c => c.Id, order.ClientId);

                UpdateDefinition<Client> clientUpdate = Builders<Client>.Update.Inc(c => c.OrdersCount, 1);

                UpdateResult updateClientResult = await repository.Clients.UpdateOneAsync(session, clientFilter, clientUpdate);

                bool couponResult;

                if (order.Coupon != null)
                {
                    FilterDefinition<Coupon> couponFilter = Builders<Coupon>.Filter.Where(c => c.Id == order.Coupon.CouponId && c.RemainingUsage != null);

                    UpdateDefinition<Coupon> couponUpdate = Builders<Coupon>.Update
                        .Inc(c => c.RemainingUsage, -1)
                        .Push(c => c.Clients, order.ClientId);

                    UpdateResult updateCouponResult = await repository.Coupons.UpdateOneAsync(session, couponFilter, couponUpdate);

                    couponResult = updateCouponResult.IsAcknowledged;
                }
                else
                {
                    couponResult = true;
                }

                bool offerResult;

                if (order.Offer != null)
                {
                    FilterDefinition<Offer> offerFilter = Builders<Offer>.Filter.Where(o => o.Id == order.Offer.OfferId && o.RemainingUsage != null);

                    UpdateDefinition<Offer> offerUpdate = Builders<Offer>.Update
                        .Inc(o => o.RemainingUsage, -1);

                    UpdateResult updateOfferResult = await repository.Offers.UpdateOneAsync(session, offerFilter, offerUpdate);

                    offerResult = updateOfferResult.IsAcknowledged;
                }
                else
                {
                    offerResult = true;
                }

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = updateOrderResult.IsModified()
                    && updateClientResult.IsModified() && couponResult && offerResult;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, ex,
                    "Error in orders transactional repository, couldn't confirm order");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> ConfirmCartOrder(Order order, PaymentMethod? paymentMethod, string note)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Where(o => o.Id == order.Id && o.ClientId == order.ClientId
                    && o.OrderStatus == OrderStatus.UnConfirmed);

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.OrderType, OrderType.HasCart)
                    .Set(o => o.Note, note)
                    .Set(o => o.ConfirmationTime, DateTime.UtcNow)
                    .Set(o => o.OrderStatus, OrderStatus.Confirmed);

                if (paymentMethod != null)
                {
                    orderUpdate = orderUpdate
                        .Set(o => o.PaymentMethod, paymentMethod)
                        .Set(o => o.ClientOrderPaymentStatus, paymentMethod == PaymentMethod.Cash ? ClientOrderPaymentStatus.CashPayment : ClientOrderPaymentStatus.ElectronicPayment);
                }

                UpdateResult updateOrderResult = await repository.Orders.UpdateOneAsync(session, orderFilter, orderUpdate);

                FilterDefinition<Client> clientFilter = Builders<Client>.Filter.Eq(c => c.Id, order.ClientId);

                UpdateDefinition<Client> clientUpdate = Builders<Client>.Update.Inc(c => c.OrdersCount, 1);

                UpdateResult updateClientResult = await repository.Clients.UpdateOneAsync(session, clientFilter, clientUpdate);

                bool couponResult;

                if (order.Coupon != null)
                {

                    FilterDefinition<Coupon> couponFilter = Builders<Coupon>.Filter.Where(c => c.Id == order.Coupon.CouponId && c.RemainingUsage != null);

                    UpdateDefinition<Coupon> couponUpdate = Builders<Coupon>.Update
                        .Inc(c => c.RemainingUsage, -1)
                        .Push(c => c.Clients, order.ClientId);

                    UpdateResult updateCouponResult = await repository.Coupons.UpdateOneAsync(session, couponFilter, couponUpdate);

                    couponResult = updateCouponResult.IsAcknowledged;
                }
                else
                {
                    couponResult = true;
                }

                bool offerResult;

                if (order.Offer != null)
                {
                    FilterDefinition<Offer> offerFilter = Builders<Offer>.Filter.Where(o => o.Id == order.Offer.OfferId && o.RemainingUsage != null);

                    UpdateDefinition<Offer> offerUpdate = Builders<Offer>.Update
                        .Inc(o => o.RemainingUsage, -1);

                    UpdateResult updateOfferResult = await repository.Offers.UpdateOneAsync(session, offerFilter, offerUpdate);

                    offerResult = updateOfferResult.IsAcknowledged;
                }
                else
                {
                    offerResult = true;
                }

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = updateOrderResult.IsModified()
                    && updateClientResult.IsModified() && couponResult && offerResult;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, ex,
                    "Error in orders transactional repository queries repository, couldn't confirm order");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> ConfirmCartOrderPayment(Order order)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Where(o => o.Id == order.Id && o.ClientId == order.ClientId
                    && o.OrderStatus == OrderStatus.UnConfirmed
                    && (o.PaymentMethod == null || o.PaymentMethod == PaymentMethod.Cash));

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.OrderType, OrderType.HasCart)
                    .Set(o => o.ConfirmationTime, DateTime.UtcNow)
                    .Set(o => o.OrderStatus, OrderStatus.Confirmed)
                    .Set(o => o.PaymentMethod, order.PaymentDetails.PaymentMethod)
                    .Set(o => o.PaymentDetails, order.PaymentDetails)
                    .Set(o => o.ClientOrderPaymentStatus, ClientOrderPaymentStatus.ElectronicPayment);

                UpdateResult updateOrderResult = await repository.Orders.UpdateOneAsync(session, orderFilter, orderUpdate);

                FilterDefinition<Client> clientFilter = Builders<Client>.Filter.Eq(c => c.Id, order.ClientId);

                UpdateDefinition<Client> clientUpdate = Builders<Client>.Update.Inc(c => c.OrdersCount, 1);

                UpdateResult updateClientResult = await repository.Clients.UpdateOneAsync(session, clientFilter, clientUpdate);

                bool couponResult;

                if (order.Coupon != null)
                {
                    FilterDefinition<Coupon> couponFilter = Builders<Coupon>.Filter.Where(c => c.Id == order.Coupon.CouponId && c.RemainingUsage != null);

                    UpdateDefinition<Coupon> couponUpdate = Builders<Coupon>.Update
                        .Inc(c => c.RemainingUsage, -1)
                        .Push(c => c.Clients, order.ClientId);

                    UpdateResult updateCouponResult = await repository.Coupons.UpdateOneAsync(session, couponFilter, couponUpdate);

                    couponResult = updateCouponResult.IsAcknowledged;
                }
                else
                {
                    couponResult = true;
                }

                bool offerResult;

                if (order.Offer != null)
                {
                    FilterDefinition<Offer> offerFilter = Builders<Offer>.Filter.Where(o => o.Id == order.Offer.OfferId && o.RemainingUsage != null);

                    UpdateDefinition<Offer> offerUpdate = Builders<Offer>.Update
                        .Inc(o => o.RemainingUsage, -1);

                    UpdateResult updateOfferResult = await repository.Offers.UpdateOneAsync(session, offerFilter, offerUpdate);

                    offerResult = updateOfferResult.IsAcknowledged;
                }
                else
                {
                    offerResult = true;
                }

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = updateOrderResult.IsModified()
                    && updateClientResult.IsModified() && couponResult && offerResult;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, ex,
                    "Error in orders transactional repository queries repository, couldn't confirm order");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> UpdateCaptainLocation(ObjectId captainId, List<ObjectId> ordersIds, UpdateLocationModel model)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FieldDefinition<Order, ObjectId> orderIdField = new ExpressionFieldDefinition<Order, ObjectId>(o => o.Id);

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.CaptainId, captainId)
                    & Builders<Order>.Filter.In(orderIdField, ordersIds);

                GeoJsonPoint<GeoJson2DGeographicCoordinates> captainLocation =
                    new(new(longitude: model.Longitude, latitude: model.Latitude));

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update.Set(c => c.CaptainLocation, captainLocation);

                UpdateResult updateOrderResult = await repository.Orders.UpdateOneAsync(session, orderFilter, orderUpdate);

                FilterDefinition<Captain> captainFilter = Builders<Captain>.Filter.Eq(c => c.Id, captainId);

                UpdateDefinition<Captain> captainUpdate = Builders<Captain>.Update
                    .Set(c => c.Location, captainLocation)
                    .Set(c => c.LastLocationUpdate, DateTime.UtcNow);

                UpdateResult updateCaptainResult = await repository.Captains.UpdateOneAsync(session, captainFilter, captainUpdate);

                var orderClientId = new ExpressionFieldDefinition<Order, ObjectId>(o => o.ClientId);

                var clientIdField = new ExpressionFieldDefinition<Client, ObjectId>(c => c.Id);

                var resultField = new ExpressionFieldDefinition<OrderClientInfo, AccountNotificationInfo>(o => o.Client).RenderField();

                var lookUpStage = PipelineStageDefinitionBuilder.Lookup<Order, Client, BsonDocument>(repository.Clients, orderClientId, clientIdField, @as: resultField);

                var unwindStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderClientInfo>(resultField);

                IAggregateFluent<OrderClientInfo> aggregate = repository.Orders
                    .Aggregate(session)
                    .Match(orderFilter)
                    .AppendStage(lookUpStage)
                    .AppendStage(unwindStage);

                List<OrderClientInfo> orderClientInfo = await aggregate.ToListAsync();

                /*                List<OrderClientInfo> orderClientInfo = await repository.Orders
                                    .AsQueryable(session)
                                    .Where(o => o.CaptainId == captainId && ordersIds.Contains(o.Id))
                                    .Join(repository.Clients, o => o.ClientId, c => c.Id, (o, c) => new OrderClientInfo()
                                    {
                                        Id = o.Id,
                                        Client = new AccountNotificationInfo()
                                        {
                                            Id = c.Id,
                                            Token = c.Token,
                                            Uid = c.Uid,
                                            Language = c.Language,
                                            EnableNotifications = c.EnableNotifications
                                        },
                                        OrdersReceivingPlatform = o.OrdersReceivingPlatform,
                                        ArrivedAtStoreTime = o.ArrivedAtStoreTime,
                                    }).ToListAsync();*/

                await session.CommitTransactionAsync();

                operationResult.Result = updateCaptainResult.IsAcknowledged && updateOrderResult.IsAcknowledged;
                operationResult.IsModified
                    = updateOrderResult.IsModified() && updateCaptainResult.IsModified();

                operationResult.Data = orderClientInfo;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, ex,
                    "Error in orders transactional repository, couldn't update captain and order");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> CaptainAcceptOrder(Order order, Captain captain, List<OrderChatMessage> messages)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Where(o => o.Id == order.Id && o.CaptainId == null
                    && o.OrderStatus == OrderStatus.Confirmed);

                CaptainOrderResponse captainResponse = new CaptainOrderResponse()
                {
                    Id = ObjectId.GenerateNewId(),
                    CaptainId = captain.Id,
                    CaptainAction = CaptainOrderAction.Accept,
                    ResponseTime = DateTime.UtcNow
                };

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.CaptainId, captain.Id)
                    .Set(o => o.CaptainsCompanyId, captain.CompanyId)
                    .Set(o => o.CaptainLocation, captain.Location)
                    .Set(o => o.AcceptanceTime, DateTime.UtcNow)
                    .Set(o => o.OrderStatus, OrderStatus.AcceptedByCaptain)
                    .AddToSet(o => o.OrderDispatch.Responses, captainResponse);

                FindOneAndUpdateOptions<Order, CaptainOrderSummary> updateOrderOptions = new FindOneAndUpdateOptions<Order, CaptainOrderSummary>()
                {
                    Projection = Builders<Order>.Projection.As<CaptainOrderSummary>()
                };

                CaptainOrderSummary updatedOrder = await repository.Orders.FindOneAndUpdateAsync(session, orderFilter, orderUpdate, updateOrderOptions);

                FilterDefinition<Captain> captainFilter = Builders<Captain>.Filter.Eq(c => c.Id, captain.Id);

                UpdateDefinition<Captain> captainUpdate = Builders<Captain>.Update
                    .Push(c => c.CurrentOrders, order.Id)
                    .Inc(c => c.OrdersCount, 1);

                captain = await repository.Captains.FindOneAndUpdateAsync(session, captainFilter, captainUpdate);

                OrderChat orderChat = new OrderChat()
                {
                    OrderId = order.Id,
                    ClientId = order.ClientId,
                    CaptainId = captain.Id,
                    Messages = messages
                };

                await repository.OrdersChats.InsertOneAsync(session, orderChat);

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = true;
                operationResult.Data = new AcceptedOrderModel()
                {
                    Captain = captain,
                    Order = updatedOrder
                };
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, ex,
                    "Error in orders transactional repository, couldn't update captain and order");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> ChangeCaptain(Order order, Captain captain)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Where(o => o.Id == order.Id && o.CaptainId == order.CaptainId
                    && (o.OrderStatus == OrderStatus.AcceptedByCaptain || o.OrderStatus == OrderStatus.CaptainPickedUp));

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.CaptainId, captain.Id)
                    .Set(o => o.CaptainsCompanyId, captain.CompanyId)
                    .Set(o => o.CaptainLocation, captain.Location);

                UpdateResult orderUpdateResult = await repository.Orders.UpdateOneAsync(session, orderFilter, orderUpdate);

                FilterDefinition<Captain> oldCaptainFilter = Builders<Captain>.Filter.Eq(c => c.Id, order.CaptainId.Value);

                UpdateDefinition<Captain> oldCaptainUpdate = Builders<Captain>.Update
                    .Pull(c => c.CurrentOrders, order.Id);

                UpdateResult oldCaptainUpdateResult = await repository.Captains.UpdateOneAsync(session, oldCaptainFilter, oldCaptainUpdate);

                FilterDefinition<Captain> newCaptainFilter = Builders<Captain>.Filter.Eq(c => c.Id, captain.Id);

                UpdateDefinition<Captain> newCaptainUpdate = Builders<Captain>.Update
                    .Push(c => c.CurrentOrders, order.Id)
                    .Inc(c => c.OrdersCount, 1);

                UpdateResult newCaptainUpdateResult = await repository.Captains.UpdateOneAsync(session, newCaptainFilter, newCaptainUpdate);

                await session.CommitTransactionAsync();

                operationResult.Result = orderUpdateResult.IsAcknowledged && oldCaptainUpdateResult.IsAcknowledged && newCaptainUpdateResult.IsAcknowledged;
                operationResult.IsModified = orderUpdateResult.IsModified() && oldCaptainUpdateResult.IsModified() && newCaptainUpdateResult.IsModified();
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, ex,
                    "Error in orders transactional repository, couldn't change order captain");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> CaptainPickedUpOrder(Order order, OrderInvoice orderInvoice, List<OrderChatMessage> messages)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Where(o => o.Id == order.Id && o.CaptainId == order.CaptainId
                    && (o.OrderStatus == OrderStatus.AcceptedByCaptain || o.OrderStatus == OrderStatus.CaptainPickedUp));

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.PickUpTime, DateTime.UtcNow)
                    .Set(o => o.OrderStatus, OrderStatus.CaptainPickedUp);

                if (orderInvoice != null)
                {
                    orderUpdate = orderUpdate
                        .Set(o => o.ProductsPrice, order.ProductsPrice)
                        .Set(o => o.NetAmount, order.NetAmount)
                        .Push(o => o.Invoices, orderInvoice);
                }

                Order updatedOrder = await repository.Orders.FindOneAndUpdateAsync(session, orderFilter, orderUpdate);

                /*                bool clientPaymentResult;

                                if (clientPayment != null)
                                {
                                    await repository.ClientsPayments.InsertOneAsync(session, clientPayment);

                                    decimal paymentsSum = await repository.ClientsPayments.AsQueryable(session)
                                        .Where(cp => cp.ClientId == order.ClientId).SumAsync(cp => cp.Amount);

                                    decimal duesSum = await repository.ClientsDues.AsQueryable(session)
                                        .Where(cd => cd.ClientId == order.ClientId).SumAsync(cd => cd.Amount);

                                    decimal walletBalance = Math.Round(paymentsSum - duesSum, 2, MidpointRounding.ToPositiveInfinity);

                                    Expression<Func<Client, bool>> clientFilter = c => c.Id == order.ClientId;

                                    UpdateDefinition<Client> clientUpdate = Builders<Client>.Update.Set(c => c.Wallet, walletBalance);

                                    UpdateResult clientUpdateResult = await repository.Clients.UpdateOneAsync(session, clientFilter, clientUpdate);

                                    clientPaymentResult = clientUpdateResult.IsModified();
                                }
                                else
                                {
                                    clientPaymentResult = true;
                                }*/

                bool updateChatResult;

                if (messages.Count > 0)
                {
                    FilterDefinition<OrderChat> orderChatFilter = Builders<OrderChat>.Filter.Where(o => o.OrderId == order.Id
                        && o.ClientId == order.ClientId && o.CaptainId == order.CaptainId);

                    UpdateDefinition<OrderChat> orderChatUpdate = Builders<OrderChat>.Update.PushEach(o => o.Messages, messages);

                    UpdateResult chatUpdate = await repository.OrdersChats.UpdateOneAsync(session, orderChatFilter, orderChatUpdate);

                    updateChatResult = chatUpdate.IsModified();
                }
                else
                {
                    updateChatResult = true;
                }

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = updatedOrder != null;
                operationResult.Data = updatedOrder;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, ex,
                    "Error in orders transactional repository, couldn't pick up order");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> CaptainFinishOrder(Order order, CaptainRateModel model, CaptainDue captainDue, CaptainPayment captainPayment,
            ClientDue clientDue, ClientPayment clientPayment, StoreDue storeDue, CompanyPayment companyPayment)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Where(o => o.Id == order.Id && o.CaptainId == order.CaptainId
                    && o.OrderStatus == OrderStatus.CaptainPickedUp);

                CaptainOrderDuesStatus captainDuesStatus = captainPayment != null ? CaptainOrderDuesStatus.HasDues : CaptainOrderDuesStatus.NoDues;

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.VatValue, order.VatValue)
                    .Set(o => o.CaptainFees, order.CaptainFees)
                    .Set(o => o.DropOffTime, DateTime.UtcNow)
                    .Set(o => o.OrderStatus, OrderStatus.CaptainDroppedOff)
                    .Set(o => o.CaptainDuesStatus, captainDuesStatus)
                    .Set(o => o.CaptainDidRate, true)
                    .Set(o => o.CaptainWallet, order.CaptainWallet)
                    .Set(o => o.CaptainCompanyPayment, companyPayment?.Amount);

                if (order.PaymentMethod == null)
                {
                    orderUpdate = orderUpdate
                        .Set(o => o.PaymentMethod, PaymentMethod.Cash)
                        .Set(o => o.ClientOrderPaymentStatus, ClientOrderPaymentStatus.CashPayment);
                }

                if (order.PaymentMethod == PaymentMethod.Cash)
                {
                    orderUpdate = orderUpdate.Set(o => o.ClientOrderPaymentStatus, ClientOrderPaymentStatus.CashPayment);
                }

                Order updatedOrder = await repository.Orders.FindOneAndUpdateAsync(session, orderFilter, orderUpdate);

                FilterDefinition<Captain> captainFilter = Builders<Captain>.Filter.Eq(c => c.Id, order.CaptainId)
                    & new ExpressionFilterDefinition<Captain>(c => c.CurrentOrders.Any(o => o == order.Id));

                UpdateDefinition<Captain> captainUpdate = Builders<Captain>.Update
                    .Pull(o => o.CurrentOrders, order.Id);

                bool shouldUpdateCaptainWallet = false;

                if (captainDue != null)
                {
                    shouldUpdateCaptainWallet = true;

                    await repository.CaptainsDues.InsertOneAsync(session, captainDue);
                }

                if (captainPayment != null)
                {
                    shouldUpdateCaptainWallet = true;

                    await repository.CaptainsPayments.InsertOneAsync(session, captainPayment);
                }

                if (shouldUpdateCaptainWallet)
                {
                    decimal paymentsSum = await repository.CaptainsPayments.AsQueryable(session)
                        .Where(cp => cp.CaptainId == order.CaptainId).SumAsync(cp => cp.Amount);

                    decimal duesSum = await repository.CaptainsDues.AsQueryable(session)
                        .Where(cd => cd.CaptainId == order.CaptainId).SumAsync(cd => cd.Amount);

                    decimal walletBalance = Math.Round(paymentsSum - duesSum, 2, MidpointRounding.ToPositiveInfinity);

                    captainUpdate = captainUpdate.Set(c => c.Wallet, walletBalance);
                }

                UpdateResult updateCaptainResult = await repository.Captains.UpdateOneAsync(session, captainFilter, captainUpdate);

                ClientRating rating = new ClientRating()
                {
                    ClientId = order.ClientId,
                    OrderId = order.Id,
                    CaptainId = order.CaptainId.Value,
                    Rating = model.Rating,
                    Comment = model.Comment
                };

                await repository.ClientsRatings.InsertOneAsync(session, rating);

                double ratingsAvg = await repository.ClientsRatings.AsQueryable(session)
                    .Where(cp => cp.ClientId == order.ClientId).AverageAsync(cp => cp.Rating);

                FilterDefinition<Client> clientFilter = Builders<Client>.Filter.Eq(c => c.Id, order.ClientId);

                UpdateDefinition<Client> clientUpdate = Builders<Client>.Update
                    .Set(c => c.Rating, ratingsAvg);

                bool shouldUpdateClientWallet = false;

                if (clientDue != null)
                {
                    shouldUpdateClientWallet = true;

                    await repository.ClientsDues.InsertOneAsync(session, clientDue);
                }

                if (clientPayment != null)
                {
                    shouldUpdateClientWallet = true;

                    await repository.ClientsPayments.InsertOneAsync(session, clientPayment);
                }

                if (shouldUpdateClientWallet)
                {
                    decimal paymentsSum = await repository.ClientsPayments.AsQueryable(session)
                        .Where(cp => cp.ClientId == order.ClientId).SumAsync(cp => cp.Amount);

                    decimal duesSum = await repository.ClientsDues.AsQueryable(session)
                        .Where(cd => cd.ClientId == order.ClientId).SumAsync(cd => cd.Amount);

                    decimal walletBalance = Math.Round(paymentsSum - duesSum, 2, MidpointRounding.ToPositiveInfinity);

                    clientUpdate = clientUpdate.Set(c => c.Wallet, walletBalance);
                }

                UpdateResult updateClientResult = await repository.Clients.UpdateOneAsync(session, clientFilter, clientUpdate);

                bool storeDueResult;

                if (storeDue != null)
                {
                    await repository.StoresDues.InsertOneAsync(session, storeDue);

                    decimal paymentsSum = await repository.StoresPayments.AsQueryable(session)
                        .Where(sp => sp.StoreId == storeDue.StoreId).SumAsync(sp => sp.Amount);

                    decimal duesSum = await repository.StoresDues.AsQueryable(session)
                        .Where(sd => sd.StoreId == storeDue.StoreId).SumAsync(sd => sd.Amount);

                    decimal walletBalance = Math.Round(paymentsSum - duesSum, 2, MidpointRounding.ToPositiveInfinity);

                    FilterDefinition<Store> storeFilter = Builders<Store>.Filter.Eq(s => s.Id, storeDue.StoreId);

                    UpdateDefinition<Store> storeUpdate = Builders<Store>.Update.Set(c => c.Wallet, walletBalance);

                    UpdateResult updateStoreResult = await repository.Stores.UpdateOneAsync(session, storeFilter, storeUpdate);

                    storeDueResult = updateStoreResult.IsAcknowledged;
                }
                else
                {
                    storeDueResult = true;
                }

                bool companyPaymentResult;

                if (companyPayment != null)
                {
                    await repository.CompaniesPayments.InsertOneAsync(session, companyPayment);

                    decimal paymentsSum = await repository.CompaniesPayments.AsQueryable(session)
                        .Where(sp => sp.CompanyId == companyPayment.CompanyId).SumAsync(cp => cp.Amount);

                    decimal duesSum = await repository.CompaniesDues.AsQueryable(session)
                        .Where(sd => sd.CompanyId == companyPayment.CompanyId).SumAsync(cd => cd.Amount);

                    decimal walletBalance = Math.Round(paymentsSum - duesSum, 2, MidpointRounding.ToPositiveInfinity);

                    FilterDefinition<Company> companyFilter = Builders<Company>.Filter.Eq(s => s.Id, companyPayment.CompanyId);

                    UpdateDefinition<Company> companyUpdate = Builders<Company>.Update.Set(c => c.Wallet, walletBalance);

                    UpdateResult updateCompanyResult = await repository.Companies.UpdateOneAsync(session, companyFilter, companyUpdate);

                    companyPaymentResult = updateCompanyResult.IsAcknowledged;
                }
                else
                {
                    companyPaymentResult = true;
                }

                await session.CommitTransactionAsync();

                bool ca = updateCaptainResult.IsAcknowledged;
                bool cl = updateClientResult.IsAcknowledged;

                operationResult.Result = operationResult.IsModified
                    = updatedOrder != null && ca && cl && storeDueResult && companyPaymentResult;
                operationResult.Data = updatedOrder;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, ex,
                    "Error in orders transactional repository, couldn't finish order and rate client");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> CancelOrder(Order order, CancelOrderViewModel model, OrderCancellation orderCancellation)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter
                    .Where(o => o.Id == order.Id && (o.OrderStatus == OrderStatus.Confirmed || o.OrderStatus == OrderStatus.AcceptedByCaptain
                    || o.OrderStatus == OrderStatus.CaptainPickedUp || o.OrderStatus == OrderStatus.NoCaptainsFound));

                OrderStatus orderStatus = model.AccountType == AccountType.Client ? OrderStatus.CanceledByClient
                    : OrderStatus.CanceledByCaptain;

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.OrderStatus, orderStatus)
                    .Set(o => o.OrderCancellation, orderCancellation);

                UpdateResult updateOrderResult = await repository.Orders.UpdateOneAsync(session, orderFilter, orderUpdate);

                FilterDefinition<Captain> captainFilter = Builders<Captain>.Filter.Eq(c => c.Id, order.CaptainId)
                    & new ExpressionFilterDefinition<Captain>(c => c.CurrentOrders.Any(o => o == order.Id));

                UpdateDefinition<Captain> captainUpdate = Builders<Captain>.Update
                    .Pull(o => o.CurrentOrders, order.Id);

                UpdateResult updateCaptainResult = await repository.Captains.UpdateOneAsync(session, captainFilter, captainUpdate);

                bool couponResult;

                if (order.Coupon != null && (order.CaptainId == null || model.AccountType != AccountType.Client))
                {
                    FilterDefinition<Coupon> couponFilter = Builders<Coupon>.Filter.Eq(c => c.Id, order.Coupon.CouponId);

                    string updateRemainingUsageStage = $$"""
                        {
                            $set: {
                                RemainingUsage: {
                                    $cond: {
                                        if: {
                                            $ne: [
                                                "$RemainingUsage",
                                                null
                                            ]
                                        },
                                        then: {
                                           $add: [
                                               "$RemainingUsage",
                                               1
                                           ]
                                        },
                                        else: null
                                    }
                                },
                            }
                        }
                        """;

                    string updateClientsStage = $$"""
                        {
                            $set: {
                                Clients: {
                                    $setDifference: [
                                        "$Clients",
                                        [ ObjectId("{{order.ClientId}}") ]
                                    ]
                                },
                            }
                        }
                        """;

                    PipelineDefinition<Coupon, Coupon> updateCouponPipeline = PipelineDefinition<Coupon, Coupon>.Create(updateRemainingUsageStage, updateClientsStage);

                    UpdateDefinition<Coupon> couponUpdate = new PipelineUpdateDefinition<Coupon>(updateCouponPipeline);

                    UpdateResult updateCouponResult = await repository.Coupons.UpdateOneAsync(session, couponFilter, couponUpdate);

                    couponResult = updateCouponResult.IsAcknowledged;
                }
                else
                {
                    couponResult = true;
                }

                bool offerResult;

                if (order.Offer != null)
                {
                    FilterDefinition<Offer> offerFilter = Builders<Offer>.Filter.Where(o => o.Id == order.Offer.OfferId && o.RemainingUsage != null);

                    UpdateDefinition<Offer> offerUpdate = Builders<Offer>.Update
                        .Inc(o => o.RemainingUsage, 1);

                    UpdateResult updateOfferResult = await repository.Offers.UpdateOneAsync(session, offerFilter, offerUpdate);

                    offerResult = updateOfferResult.IsAcknowledged;
                }
                else
                {
                    offerResult = true;
                }

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified
                    = updateOrderResult.IsModified() && updateCaptainResult.IsAcknowledged && offerResult && couponResult;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, ex,
                    "Error in orders transactional repository, couldn't cancel the order");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> NoCaptainFound(Order order)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Where(o => o.Id == order.Id && o.OrderStatus == OrderStatus.Confirmed);

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.OrderStatus, OrderStatus.NoCaptainsFound);

                UpdateResult updateOrderResult = await repository.Orders.UpdateOneAsync(session, orderFilter, orderUpdate);

                bool couponResult;

                if (order.Coupon != null)
                {
                    FilterDefinition<Coupon> couponFilter = Builders<Coupon>.Filter.Eq(c => c.Id, order.Coupon.CouponId);

                    string updateRemainingUsageStage = $$"""
                        {
                            $set: {
                                RemainingUsage: {
                                    $cond: {
                                        if: {
                                            $ne: [
                                                "$RemainingUsage",
                                                null
                                            ]
                                        },
                                        then: {
                                           $add: [
                                               "$RemainingUsage",
                                               1
                                           ]
                                        },
                                        else: null
                                    }
                                },
                            }
                        }
                        """;

                    string updateClientsStage = $$"""
                        {
                            $set: {
                                Clients: {
                                    $setDifference: [
                                        "$Clients",
                                        [ ObjectId("{{order.ClientId}}") ]
                                    ]
                                },
                            }
                        }
                        """;

                    PipelineDefinition<Coupon, Coupon> updateCouponPipeline = PipelineDefinition<Coupon, Coupon>.Create(updateRemainingUsageStage, updateClientsStage);

                    UpdateDefinition<Coupon> couponUpdate = new PipelineUpdateDefinition<Coupon>(updateCouponPipeline);

                    UpdateResult updateCouponResult = await repository.Coupons.UpdateOneAsync(session, couponFilter, couponUpdate);

                    couponResult = updateCouponResult.IsAcknowledged;
                }
                else
                {
                    couponResult = true;
                }

                bool offerResult;

                if (order.Offer != null)
                {
                    FilterDefinition<Offer> offerFilter = Builders<Offer>.Filter.Where(o => o.Id == order.Offer.OfferId && o.RemainingUsage != null);

                    UpdateDefinition<Offer> offerUpdate = Builders<Offer>.Update
                        .Inc(o => o.RemainingUsage, 1);

                    UpdateResult updateOfferResult = await repository.Offers.UpdateOneAsync(session, offerFilter, offerUpdate);

                    offerResult = updateOfferResult.IsAcknowledged;
                }
                else
                {
                    offerResult = true;
                }

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified
                    = updateOrderResult.IsModified() && offerResult && couponResult;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, ex,
                    "Error in orders transactional repository, couldn't change order status to no captain found");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> ClientFinishOrder(Order order, ClientRateModel model)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Where(o => o.Id == order.Id && o.ClientId == order.ClientId
                    && o.OrderStatus == OrderStatus.CaptainDroppedOff);

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.ClientDidRate, true);

                UpdateResult updateOrderResult = await repository.Orders.UpdateOneAsync(session, orderFilter, orderUpdate);

                CaptainRating captainRating = new CaptainRating()
                {
                    CaptainId = order.CaptainId.Value,
                    OrderId = order.Id,
                    ClientId = order.ClientId,
                    Rating = model.CaptainRating,
                    Comment = model.CaptainComment
                };

                await repository.CaptainsRatings.InsertOneAsync(session, captainRating);

                double captainsRatingAvg = await repository.CaptainsRatings.AsQueryable(session)
                    .Where(cp => cp.CaptainId == order.CaptainId).AverageAsync(cp => cp.Rating);

                FilterDefinition<Captain> captainFilter = Builders<Captain>.Filter.Eq(c => c.Id, order.CaptainId);

                UpdateDefinition<Captain> captainUpdate = Builders<Captain>.Update.Set(c => c.Rating, captainsRatingAvg);

                UpdateResult updateCaptainResult = await repository.Captains.UpdateOneAsync(session, captainFilter, captainUpdate);

                bool storeRatingResult;

                if (order.StoreId != null)
                {
                    StoreRating storeRating = new StoreRating()
                    {
                        StoreId = order.StoreId.Value,
                        OrderId = order.Id,
                        ClientId = order.ClientId,
                        Rating = model.StoreRating.Value,
                        Comment = model.StoreComment
                    };

                    await repository.StoresRatings.InsertOneAsync(session, storeRating);

                    double storeRatingAvg = await repository.StoresRatings.AsQueryable(session)
                        .Where(sr => sr.StoreId == order.StoreId.Value).AverageAsync(sr => sr.Rating);

                    FilterDefinition<Store> storeFilter = Builders<Store>.Filter.Eq(c => c.Id, order.StoreId.Value);

                    UpdateDefinition<Store> storeUpdate = Builders<Store>.Update.Set(s => s.Rating, storeRatingAvg);

                    UpdateResult updateStoreRatingResult = await repository.Stores.UpdateOneAsync(session, storeFilter, storeUpdate);

                    storeRatingResult = updateStoreRatingResult.IsAcknowledged;
                }
                else
                {
                    storeRatingResult = true;
                }

                await session.CommitTransactionAsync();

                bool o = updateOrderResult.IsAcknowledged;
                bool ca = updateCaptainResult.IsAcknowledged;

                operationResult.Result = operationResult.IsModified = o && ca && storeRatingResult;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, ex,
                    "Error in orders transactional repository, couldn't rate captain");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> UpdateCaptainPayoutStatus(ObjectId orderId, ObjectId captainPaymentId, CaptainOrderDuesStatus status, PaymentDetails paymentDetails)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.CaptainDuesStatus, status);

                UpdateResult updateOrderResult = await repository.Orders.UpdateOneAsync(session, orderFilter, orderUpdate);

                bool updateCaptainPaymentResult;

                if (paymentDetails != null)
                {
                    FilterDefinition<CaptainPayment> captainPaymentFilter = Builders<CaptainPayment>.Filter.Eq(cp => cp.Id, captainPaymentId);

                    UpdateDefinition<CaptainPayment> captainPaymentUpdate = Builders<CaptainPayment>.Update
                        .Set(cp => cp.PaymentDetails, paymentDetails);

                    updateCaptainPaymentResult = (await repository.CaptainsPayments.UpdateOneAsync(session, captainPaymentFilter, captainPaymentUpdate)).IsAcknowledged;
                }
                else
                {
                    updateCaptainPaymentResult = true;
                }

                await session.CommitTransactionAsync();

                operationResult.Result = operationResult.IsModified = updateOrderResult.IsAcknowledged && updateCaptainPaymentResult;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, ex,
                    "Error in orders transactional repository, couldn't update order and captain payment details");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> SentCaptainPayout(ObjectId orderId, ObjectId captainPaymentId, PaymentDetails paymentDetails)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.CaptainDuesStatus, CaptainOrderDuesStatus.Sending);

                UpdateResult updateOrderResult = await repository.Orders.UpdateOneAsync(session, orderFilter, orderUpdate);

                FilterDefinition<CaptainPayment> captainPaymentFilter = Builders<CaptainPayment>.Filter.Eq(cp => cp.Id, captainPaymentId);

                UpdateDefinition<CaptainPayment> captainPaymentUpdate = Builders<CaptainPayment>.Update
                    .Set(cp => cp.PaymentDetails, paymentDetails);

                UpdateResult updateCaptainPaymentResult = await repository.CaptainsPayments.UpdateOneAsync(session, captainPaymentFilter, captainPaymentUpdate);

                await session.CommitTransactionAsync();

                bool o = updateOrderResult.IsAcknowledged;
                bool cp = updateCaptainPaymentResult.IsAcknowledged;

                operationResult.Result = operationResult.IsModified = o && cp;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, ex,
                    "Error in orders transactional repository, couldn't update order and captain payment details");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }

        public async Task<DatabaseOperationResult> CaptainPayoutSucceeded(ObjectId orderId, ObjectId captainPaymentId, PaymentDetails paymentDetails, CaptainDue captainDue)
        {
            DatabaseOperationResult operationResult = new DatabaseOperationResult();

            IClientSessionHandle session = null;

            try
            {
                session = await repository.GetSessionAsync();

                session.StartTransaction();

                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update
                    .Set(o => o.CaptainDuesStatus, CaptainOrderDuesStatus.SentSuccessfully);

                UpdateResult updateOrderResult = await repository.Orders.UpdateOneAsync(session, orderFilter, orderUpdate);

                FilterDefinition<CaptainPayment> captainPaymentFilter = Builders<CaptainPayment>.Filter.Eq(cp => cp.Id, captainPaymentId);

                UpdateDefinition<CaptainPayment> captainPaymentUpdate = Builders<CaptainPayment>.Update
                    .Set(cp => cp.PaymentDetails, paymentDetails);

                UpdateResult updateCaptainPaymentResult = await repository.CaptainsPayments.UpdateOneAsync(session, captainPaymentFilter, captainPaymentUpdate);

                await repository.CaptainsDues.InsertOneAsync(session, captainDue);

                decimal paymentsSum = await repository.CaptainsPayments.AsQueryable(session)
                    .Where(cp => cp.CaptainId == captainDue.CaptainId).SumAsync(cp => cp.Amount);

                decimal duesSum = await repository.CaptainsDues.AsQueryable(session)
                    .Where(cd => cd.CaptainId == captainDue.CaptainId).SumAsync(cd => cd.Amount);

                decimal walletBalance = Math.Round(paymentsSum - duesSum, 2, MidpointRounding.ToPositiveInfinity);

                FilterDefinition<Captain> captainFilter = Builders<Captain>.Filter.Eq(c => c.Id, captainDue.CaptainId);

                UpdateDefinition<Captain> captainUpdate = Builders<Captain>.Update.Set(c => c.Wallet, walletBalance);

                UpdateResult updateCaptainResult = await repository.Captains.UpdateOneAsync(session, captainFilter, captainUpdate);

                await session.CommitTransactionAsync();

                bool o = updateOrderResult.IsAcknowledged;
                bool cp = updateCaptainPaymentResult.IsAcknowledged;
                bool cd = updateCaptainResult.IsAcknowledged;

                operationResult.Result = operationResult.IsModified = o && cp && cd;
            }
            catch (Exception ex)
            {
                operationResult.Error = ex;

                logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, ex,
                    "Error in orders transactional repository, couldn't update order and add captain due");

                try
                {
                    await session?.AbortTransactionAsync();
                }
                catch (Exception abortException)
                {
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, abortException, "Failed to abort transaction");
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
                    logger.LogWarning(LoggingEvents.OrdersTransactionalRepository, disposeException, "Failed to dispose transaction session");
                }
            }

            return operationResult;
        }
    }
}
