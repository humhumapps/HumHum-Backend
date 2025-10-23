using HumHum.Backend.ApiModels.Clients;
using HumHum.Backend.Attributes;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver.GeoJsonObjectModel;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("Orders")]
    public class Order : DatabaseDocument
    {
        public const string SerialNumberUniqueIndex = "order_serial_number_unique_index";

        public ObjectId ClientId { get; set; }

        public ObjectId? CaptainId { get; set; }

        public ObjectId? StoreId { get; set; }

        public ObjectId? BranchId { get; set; }

        [JsonIgnore]
        public string ExternalBranchId { get; set; }

        public ObjectId? EmployeeId { get; set; }

        public ObjectId? CaptainsCompanyId { get; set; }

        public int? EssalyReceiptId { get; set; }

        public string SerialNumber { get; set; }

        public OrderType OrderType { get; set; }

        public string Products { get; set; }

        public List<CartProduct> Cart { get; set; }

        public string Note { get; set; }

        public decimal ProductsPrice { get; set; }

        [JsonIgnore]
        public decimal? VatValue { get; set; }

        public decimal DeliveryPrice { get; set; }

        public decimal ServiceFees { get; set; }

        public decimal PlatformFees { get; set; }

        public decimal CaptainFees { get; set; }

        public decimal CaptainDeliveryPrice { get; set; }

        public decimal CaptainPayment { get; set; }

        public decimal? CaptainCompanyPayment { get; set; }

        public CouponUsage Coupon { get; set; }

        public OfferUsage Offer { get; set; }

        public decimal? Wallet { get; set; }

        public decimal NetAmount { get; set; }

        public int Distance { get; set; }

        public string Route { get; set; }

        public DefinedLocation PickUpLocation { get; set; }

        public DefinedLocation DropOffLocation { get; set; }

        public GeoJsonPoint<GeoJson2DGeographicCoordinates> CaptainLocation { get; set; }

        [JsonIgnore]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime StartTime { get; set; }

        [JsonIgnore]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? ConfirmationTime { get; set; }

        [JsonIgnore]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? AcceptanceTime { get; set; }

        [JsonIgnore]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? PickUpTime { get; set; }

        [JsonIgnore]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? DropOffTime { get; set; }

        public OrderStatus OrderStatus { get; set; }

        [JsonIgnore]
        public OrderDispatch OrderDispatch { get; set; }

        public PaymentMethod? PaymentMethod { get; set; }

        [JsonIgnore]
        public PaymentDetails PaymentDetails { get; set; }

        public List<OrderInvoice> Invoices { get; set; }

        [JsonIgnore]
        public OrderCancellation OrderCancellation { get; set; }

        [JsonIgnore]
        public CaptainOrderDuesStatus CaptainDuesStatus { get; set; }

        [JsonIgnore]
        public ClientOrderPaymentStatus ClientOrderPaymentStatus { get; set; }

        public bool ClientDidRate { get; set; }

        public bool CaptainDidRate { get; set; }

        [JsonIgnore]
        public bool IsCashOnlyStore { get; set; }

        [JsonIgnore]
        public bool SentDataToTGA { get; set; }

        [JsonIgnore]
        public DateTime? SentToTGADate { get; set; }

        [JsonIgnore]
        public bool SentUpdateDataToTGA { get; set; }

        [JsonIgnore]
        public DateTime? SentUpdateDataToTGADate { get; set; }

        [JsonIgnore]
        public CITCOrderData CITCOrderData { get; set; }

        [JsonIgnore]
        public decimal? CaptainWallet { get; set; }

        [JsonIgnore]
        public BranchOrdersReceivingPlatform OrdersReceivingPlatform { get; set; }

        [JsonIgnore]
        public BranchOrderStatus BranchOrderStatus { get; set; }

        [BsonIgnore]
        public StoreMenu Store { get; set; }

        [JsonIgnore]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? ArrivedAtStoreTime { get; set; }

        public static string GetOrderStatusText(OrderStatus orderStatus, ObjectId? captainId)
        {
            string orderStatusText = "";

            switch (orderStatus)
            {
                case OrderStatus.Confirmed:
                    orderStatusText = "orderConfirmed";
                    break;
                case OrderStatus.AcceptedByCaptain:
                    orderStatusText = "acceptedByCaptain";
                    break;
                case OrderStatus.CaptainPickedUp:
                    orderStatusText = "captainPickedUp";
                    break;
                case OrderStatus.CaptainDroppedOff:
                    orderStatusText = "captainDroppedOff";
                    break;
                case OrderStatus.CanceledByClient:
                    orderStatusText = "canceledByClient";
                    break;
                case OrderStatus.CanceledByCaptain:
                    orderStatusText = "canceledByCaptain";
                    break;
                case OrderStatus.NoCaptainsFound:
                    orderStatusText = "noCaptainsFound";
                    break;
            }

            return orderStatusText;
        }

        public static string GetOrderStatusDescription(OrderStatus orderStatus)
        {
            string orderStatusDescription;

            switch (orderStatus)
            {
                case OrderStatus.UnConfirmed:
                    orderStatusDescription = "errorGeneral";
                    break;
                case OrderStatus.Confirmed:
                    orderStatusDescription = "confirmedOrderStatus";
                    break;
                case OrderStatus.AcceptedByCaptain:
                    orderStatusDescription = "acceptedByCaptainOrderStatus";
                    break;
                case OrderStatus.CaptainPickedUp:
                    orderStatusDescription = "captainPickedUpOrderStatus";
                    break;
                case OrderStatus.CaptainDroppedOff:
                    orderStatusDescription = "captainDroppedOffOrderStatus";
                    break;
                case OrderStatus.CanceledByClient:
                    orderStatusDescription = "canceledByClientOrderStatus";
                    break;
                case OrderStatus.CanceledByCaptain:
                    orderStatusDescription = "canceledByCaptainOrderStatus";
                    break;
                case OrderStatus.NoCaptainsFound:
                    orderStatusDescription = "errorGeneral";
                    break;
                default:
                    orderStatusDescription = "errorGeneral";
                    break;
            }

            return orderStatusDescription;
        }

        public static string GetCaptainDuesStatusText(CaptainOrderDuesStatus captainDuesStatus)
        {
            string captainDuesStatusText = "";

            switch (captainDuesStatus)
            {
                case CaptainOrderDuesStatus.NoDues:
                    captainDuesStatusText = "captainHasNoDues";
                    break;
                case CaptainOrderDuesStatus.HasDues:
                    captainDuesStatusText = "captainHasDues";
                    break;
                case CaptainOrderDuesStatus.Sending:
                    captainDuesStatusText = "sendingDues";
                    break;
                case CaptainOrderDuesStatus.SentSuccessfully:
                    captainDuesStatusText = "duesSentSuccessfully";
                    break;
                case CaptainOrderDuesStatus.Cancelling:
                    captainDuesStatusText = "cancelling";
                    break;
                case CaptainOrderDuesStatus.Cancelled:
                    captainDuesStatusText = "duesSendingCancelled";
                    break;
                case CaptainOrderDuesStatus.ErrorOccurred:
                    captainDuesStatusText = "duesSendingFailed";
                    break;
            }

            return captainDuesStatusText;
        }

        public static string GetClientPaymentStatusText(ClientOrderPaymentStatus clientPaymentsStatus)
        {
            var clientPaymentsStatusText = "";

            switch (clientPaymentsStatus)
            {
                case ClientOrderPaymentStatus.DidNotPay:
                    clientPaymentsStatusText = "didNotPay";
                    break;
                case ClientOrderPaymentStatus.CashPayment:
                    clientPaymentsStatusText = "cashPayment";
                    break;
                case ClientOrderPaymentStatus.ElectronicPayment:
                    clientPaymentsStatusText = "electronicPayment";
                    break;
                case ClientOrderPaymentStatus.StartedRefunding:
                    clientPaymentsStatusText = "startedRefunding";
                    break;
                case ClientOrderPaymentStatus.RefundedSuccessfully:
                    clientPaymentsStatusText = "refundedSuccessfully";
                    break;
                case ClientOrderPaymentStatus.RefundFailed:
                    clientPaymentsStatusText = "refundFailed";
                    break;
            }

            return clientPaymentsStatusText;
        }
    }
}
