using HumHum.Backend.ApiModels.Grubtech.Orders;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class GrubtechApiService
    {
        private readonly MongoDatabaseRepository repository;
        private readonly HttpClient client;
        private readonly GrubtechConfig config;
        private readonly JsonSerializerSettings serializerSettings;
        private readonly ILogger<GrubtechApiService> logger;

        public GrubtechApiService(IOptions<MongoConnectionSettings> connectionsSettings,
            HttpClient client,
            IOptions<GrubtechConfig> config,
            ILogger<GrubtechApiService> logger)
        {
            this.repository = new MongoDatabaseRepository(connectionsSettings, logger);
            this.client = client;
            this.config = config.Value;
            this.logger = logger;

            serializerSettings = new JsonSerializerSettings()
            {
                ContractResolver = new CamelCasePropertyNamesContractResolver(),
                Converters = new List<JsonConverter>()
                {
                    new IsoDateTimeConverter()
                    {
                        Culture = CultureInfo.InvariantCulture
                    },
                    new StringEnumConverter()
                },
                NullValueHandling = NullValueHandling.Ignore,
                MissingMemberHandling = MissingMemberHandling.Ignore
            };
        }

        public async Task<bool> CreateOrder(ObjectId orderId, string grubtechBranchId)
        {
            try
            {
                FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

                GrubtechOrderWithClientModel order = await repository.Orders.AsQueryable()
                    .Where(o => o.Id == orderId)
                    .Join(repository.Clients, o => o.ClientId, c => c.Id, (o, c) => new GrubtechOrderWithClientModel()
                    {
                        Id = o.Id,
                        Client = new GrubtechClientModel()
                        {
                            Id = c.Id,
                            Name = c.Name,
                            MobileNumber = c.MobileNumber
                        },
                        StoreId = o.StoreId,
                        SerialNumber = o.SerialNumber,
                        Cart = o.Cart,
                        Note = o.Note,
                        ProductsPrice = o.ProductsPrice,
                        DeliveryPrice = o.DeliveryPrice,
                        Coupon = o.Coupon,
                        Offer = o.Offer,
                        Wallet = o.Wallet,
                        NetAmount = o.NetAmount,
                        DropOffLocation = o.DropOffLocation,
                        ConfirmationTime = o.ConfirmationTime,
                        PaymentMethod = o.PaymentMethod,
                        BranchOrderStatus = o.BranchOrderStatus
                    }).FirstOrDefaultAsync();

                if (order == null)
                {
                    throw new Exception($"Order with id wasn't found {orderId}");
                }

                if (order.BranchOrderStatus != BranchOrderStatus.NotSent)
                {
                    throw new Exception($"Invalid branch order status, order id {orderId} and status is {order.BranchOrderStatus}");
                }

                bool isCash = order.PaymentMethod == null || order.PaymentMethod == PaymentMethod.Cash;

                string notes = "";

                decimal couponValue = order.Coupon?.IsCashback == false ? order.Coupon.TotalValue : 0M;

                decimal offer;

                if (order.Offer != null)
                {
                    offer = order.Offer.TotalValue;
                }
                else
                {
                    offer = 0M;
                }

                decimal wallet = order.Wallet ?? 0M;

                decimal totalDiscount = couponValue + offer + wallet;

                List<GrubtechDiscount> grubtechDiscounts = new List<GrubtechDiscount>();

                if (order.Coupon != null && !order.Coupon.IsCashback)
                {
                    grubtechDiscounts.Add(new GrubtechDiscount()
                    {
                        Amount = new GrubtechMoney()
                        {
                            Amount = (int)(order.Coupon.TotalValue * 100M),
                            CurrencyCode = "SAR",
                            FormattedAmount = $"{order.Coupon.TotalValue} SAR"
                        },
                        Code = order.Coupon.SerialNumber,
                        Type = GrubtechDiscountType.Voucher
                    });
                }

                if (order.Offer != null)
                {
                    grubtechDiscounts.Add(new GrubtechDiscount()
                    {
                        Amount = new GrubtechMoney()
                        {
                            Amount = (int)(order.Offer.TotalValue * 100M),
                            CurrencyCode = "SAR",
                            FormattedAmount = $"{order.Offer.TotalValue} SAR"
                        },
                        Code = $"{order.Offer.EnglishTitle} - {order.Offer.ArabicTitle}",
                        Type = GrubtechDiscountType.Promotion
                    });
                }

                if (order.Wallet != null)
                {
                    grubtechDiscounts.Add(new GrubtechDiscount()
                    {
                        Amount = new GrubtechMoney()
                        {
                            Amount = (int)(order.Wallet * 100M),
                            CurrencyCode = "SAR",
                            FormattedAmount = $"{order.Wallet} SAR"
                        },
                        Code = "Wallet credit",
                        Type = GrubtechDiscountType.Voucher
                    });
                }

                GrubtechCreateOrder model = new GrubtechCreateOrder()
                {
                    Id = order.Id.ToString(),
                    StoreId = grubtechBranchId,
                    DisplayId = order.SerialNumber,
                    Type = GrubtechOrderType.DeliveryByFoodAggregator,
                    Delivery = null,
                    Customer = new GrubtechCustomer()
                    {
                        Name = order.Client.Name,
                        ContactNumber = order.Client.MobileNumber
                    },
                    Items = order.Cart.Select(p =>
                    {
                        if (!string.IsNullOrWhiteSpace(p.Note))
                        {
                            notes += $"{p.Note} {Environment.NewLine}";
                        }

                        List<GrubtechOrderModifier> addonsModifiers = new List<GrubtechOrderModifier>();

                        foreach (CartProductAddon productAddon in p.Addons)
                        {
                            if (productAddon.AddonType == ProductAddonType.SingleChoice || productAddon.AddonType == ProductAddonType.Numeric)
                            {
                                if (productAddon.IsSelected)
                                {
                                    GrubtechOrderModifier modifier = new GrubtechOrderModifier()
                                    {
                                        Id = productAddon.ExternalId,
                                        Quantity = productAddon.AddonType == ProductAddonType.SingleChoice ? 1 : productAddon.Count,
                                        Price = new GrubtechPrice()
                                        {
                                            UnitPrice = new GrubtechMoney()
                                            {
                                                Amount = (int)(productAddon.Price * 100M),
                                                CurrencyCode = "SAR",
                                                FormattedAmount = $"{productAddon.Price} SAR"
                                            },
                                            DiscountAmount = null,
                                            TaxAmount = new GrubtechMoney()
                                            {
                                                Amount = (int)(productAddon.Price * 0.015M * 100M),
                                                CurrencyCode = "SAR",
                                                FormattedAmount = $"{productAddon.Price * 0.015M} SAR"
                                            },
                                            TotalPrice = new GrubtechMoney()
                                            {
                                                Amount = (int)(productAddon.TotalAmount * 100M),
                                                CurrencyCode = "SAR",
                                                FormattedAmount = $"{productAddon.TotalAmount} SAR"
                                            }
                                        }
                                    };

                                    addonsModifiers.Add(modifier);
                                }
                            }
                            else
                            {
                                foreach (CartProductAddonChoice productAddonChoice in productAddon.Choices)
                                {
                                    if (productAddonChoice.IsSelected)
                                    {
                                        GrubtechOrderModifier modifier = new GrubtechOrderModifier()
                                        {
                                            Id = productAddonChoice.ExternalId,
                                            Quantity = 1,
                                            Price = new GrubtechPrice()
                                            {
                                                UnitPrice = new GrubtechMoney()
                                                {
                                                    Amount = (int)(productAddonChoice.Price * 100M),
                                                    CurrencyCode = "SAR",
                                                    FormattedAmount = $"{productAddonChoice.Price} SAR"
                                                },
                                                DiscountAmount = null,
                                                TaxAmount = new GrubtechMoney()
                                                {
                                                    Amount = (int)(productAddonChoice.Price * 0.015M * 100M),
                                                    CurrencyCode = "SAR",
                                                    FormattedAmount = $"{productAddonChoice.Price * 0.015M} SAR"
                                                },
                                                TotalPrice = new GrubtechMoney()
                                                {
                                                    Amount = (int)(productAddonChoice.Price * 100M),
                                                    CurrencyCode = "SAR",
                                                    FormattedAmount = $"{productAddonChoice.Price} SAR"
                                                }
                                            },

                                        };

                                        addonsModifiers.Add(modifier);
                                    }
                                }
                            }
                        }

                        GrubtechOrderItem item = new GrubtechOrderItem()
                        {
                            Id = p.ExternalId,
                            Quantity = p.Count,
                            Modifiers = addonsModifiers,
                            Price = new GrubtechPrice()
                            {
                                UnitPrice = new GrubtechMoney()
                                {
                                    Amount = (int)(p.Price * 100M),
                                    CurrencyCode = "SAR",
                                    FormattedAmount = $"{p.Price} SAR"
                                },
                                DiscountAmount = p.Discount != null ? new GrubtechMoney()
                                {
                                    Amount = (int)(p.TotalDiscount * 100M),
                                    CurrencyCode = "SAR",
                                    FormattedAmount = $"{p.TotalDiscount} SAR"
                                } : null,
                                TaxAmount = new GrubtechMoney()
                                {
                                    Amount = (int)(p.Price * 0.015M * 100M),
                                    CurrencyCode = "SAR",
                                    FormattedAmount = $"{p.Price * 0.015M} SAR"
                                },
                                TotalPrice = new GrubtechMoney()
                                {
                                    Amount = (int)(p.Price * 100M * p.Count),
                                    CurrencyCode = "SAR",
                                    FormattedAmount = $"{p.Price * p.Count} SAR"
                                }
                            }
                        };

                        return item;
                    }).ToList(),
                    Payment = new GrubtechPayment()
                    {
                        Status = isCash ? GrubtechPaymentStatus.Prepaid : GrubtechPaymentStatus.Unpaid,
                        Method = isCash ? GrubtechPaymentMethod.Cash : GrubtechPaymentMethod.Card,
                        Charges = new GrubtechCharges()
                        {
                            SubTotal = new GrubtechMoney()
                            {
                                Amount = (int)(order.ProductsPrice * 100M),
                                CurrencyCode = "SAR",
                                FormattedAmount = $"{order.ProductsPrice} SAR"
                            },
                            Total = new GrubtechMoney()
                            {
                                Amount = (int)(order.NetAmount * 100M),
                                CurrencyCode = "SAR",
                                FormattedAmount = $"{order.NetAmount} SAR"
                            },
                            DeliveryFee = new GrubtechMoney()
                            {
                                Amount = (int)(order.DeliveryPrice * 100M),
                                CurrencyCode = "SAR",
                                FormattedAmount = $"{order.DeliveryPrice} SAR"
                            },
                        },
                        Discounts = grubtechDiscounts
                    },
                    ScheduledOrder = null,
                    Status = "Created",
                    PlacedAt = order.ConfirmationTime.Value.ToString("o", CultureInfo.InvariantCulture),
                    Instructions = notes
                };

                string url = $"{config.ApiUrl}/orders";

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    throw new Exception($"Creating order with id {orderId} failed, response status code is {result?.statusCode.ToString()}, server response is: {Environment.NewLine}{result?.response}{Environment.NewLine} request json is: {Environment.NewLine}{json}");
                }

                UpdateDefinition<Order> orderUpdate = Builders<Order>.Update.Set(o => o.BranchOrderStatus, BranchOrderStatus.Sent);

                UpdateResult updateResult = await repository.Orders.UpdateOneAsync(orderFilter, orderUpdate);

                if (updateResult.IsAcknowledged)
                {
                    return true;
                }

                throw new Exception($"Failed to update order branch status in database, order id is {orderId}");
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.GrubtechApiService, ex, "Failed to create order {0} at Grubtech", orderId);
            }

            return false;
        }

        public async Task<bool> CancelOrder(ObjectId orderId, OrderCancellation orderCancellation)
        {
            try
            {
                string cancellationReasonName;

                if (orderCancellation.CancellationReason is ClientOrderCancellationReason)
                {
                    ClientOrderCancellationReason cancellationReason = orderCancellation.CancellationReason as ClientOrderCancellationReason;

                    cancellationReasonName = cancellationReason.ArabicName;
                }
                else if (orderCancellation.CancellationReason is CaptainOrderCancellationReason)
                {
                    CaptainOrderCancellationReason cancellationReason = orderCancellation.CancellationReason as CaptainOrderCancellationReason;

                    cancellationReasonName = cancellationReason.ArabicName;
                }
                else if (orderCancellation.OtherCancellationReason != null)
                {
                    cancellationReasonName = orderCancellation.OtherCancellationReason;
                }
                else
                {
                    cancellationReasonName = "-";
                }

                GrubtechCancelOder model = new GrubtechCancelOder()
                {
                    CancellationReason = cancellationReasonName,
                    CanceledAt = orderCancellation.CancellationTime.ToString("o", CultureInfo.InvariantCulture)
                };

                string url = $"{config.ApiUrl}/orders/{orderId}/cancel";

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    throw new Exception($"Order with id {orderId} Cancellation failed, response status code is {result?.statusCode.ToString()}, server response is {result?.response}");
                }

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.GrubtechApiService, ex, "Failed to cancel order {0} at Grubtech", orderId);
            }

            return false;
        }

        public async Task<bool> DriverAssignedToOrder(ObjectId orderId, Captain captain, DateTime assignTime)
        {
            try
            {
                DateTime eta = assignTime + TimeSpan.FromMinutes(EncryptionService.GetRandomInt(15, 24));

                GrubtechDriverAssigned model = new GrubtechDriverAssigned()
                {
                    DriverId = captain.Id.ToString(),
                    DriverName = captain.Name,
                    DriverMobileNumber = captain.MobileNumber,
                    DriverAssignedAt = assignTime.ToString("o", CultureInfo.InvariantCulture),
                    DriverETA = eta.ToString("o", CultureInfo.InvariantCulture)
                };

                string url = $"{config.ApiUrl}/orders/{orderId}/driver-assigned";

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    throw new Exception($"Failed to assign driver with order id {orderId}, response status code is {result?.statusCode.ToString()}, server response is {result?.response}");
                }

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.GrubtechApiService, ex, "Failed to assign driver {0} to order {1} at Grubtech", captain.Id, orderId);
            }

            return false;
        }

        public async Task<bool> DriverArrivedAtStore(ObjectId orderId, DateTime driverArrivalTime)
        {
            try
            {
                GrubtechDriverArrived model = new GrubtechDriverArrived()
                {
                    DriverArrivedAt = driverArrivalTime.ToString("o", CultureInfo.InvariantCulture)
                };

                string url = $"{config.ApiUrl}/orders/{orderId}/driver-arrived";

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    throw new Exception($"Failed to change order with id {orderId} status to driver arrived, response status code is {result?.statusCode.ToString()}, server response is {result?.response}");
                }

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.GrubtechApiService, ex, "Failed at sending driver arrived status for order {0} to Grubtech", orderId);
            }

            return false;
        }

        public async Task<bool> DeliveryStarted(ObjectId orderId, DateTime deliveryStartTime)
        {
            try
            {
                GrubtechDeliveryStarted model = new GrubtechDeliveryStarted()
                {
                    DeliveryStartedAt = deliveryStartTime.ToString("o", CultureInfo.InvariantCulture)
                };

                string url = $"{config.ApiUrl}/orders/{orderId}/delivery-started";

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    throw new Exception($"Failed to change order with id {orderId} status to delivery started, response status code is {result?.statusCode.ToString()}, server response is {result?.response}");
                }

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.GrubtechApiService, ex, "Failed at sending delivery status status for order {0} to Grubtech", orderId);
            }

            return false;
        }

        public async Task<bool> DeliveryCompleted(ObjectId orderId, DateTime deliveryCompleteTime)
        {
            try
            {
                GrubtechDeliveryCompleted model = new GrubtechDeliveryCompleted()
                {
                    DeliveryCompletedAt = deliveryCompleteTime.ToString("o", CultureInfo.InvariantCulture)
                };

                string url = $"{config.ApiUrl}/orders/{orderId}/delivery-completed";

                string json = await JsonConvertUtils.SerializeAsync(model, serializerSettings);

                HttpContent content = new StringContent(json, Encoding.UTF8, "application/json");

                (HttpStatusCode statusCode, string response)? result = await performRequestAsync(url, HttpMethod.Post, content);

                if (result?.statusCode.IsSuccessStatusCode() != true)
                {
                    throw new Exception($"Failed to change order with id {orderId} status to delivery completed, response status code is {result?.statusCode.ToString()}, server response is {result?.response}");
                }

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.GrubtechApiService, ex, "Failed at sending delivery completed status for order {0} to Grubtech", orderId);
            }

            return false;
        }

        private async Task<(HttpStatusCode statusCode, string response)?> performRequestAsync(string url, HttpMethod method, HttpContent content)
        {
            try
            {
                using var request = new HttpRequestMessage(method, url);

                if (content != null)
                    request.Content = content;

                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead);
                string serverResponse = await response.Content.ReadAsStringAsync();

                bool result = response.IsSuccessStatusCode;

                return new(response.StatusCode, serverResponse);
            }
            catch (Exception ex)
            {
                logger.LogError(eventId: LoggingEvents.GrubtechApiService, ex, "Failed Grubtech api call!");
            }

            return null;
        }
    }
}
