using MongoDB.Bson.Serialization.Attributes;
using System;

namespace HumHum.Backend.DataModels
{
    public class OrderCancellation
    {
/*        //Client cancellation codes
        public const string DoNotNeedOrder = "do_not_need_order";
        public const string DriverIsLate = "driver_is_late";
        public const string HighDeliveryPrice = "high_delivery_price";

        //Captain cancellation codes
        public const string LowDeliveryPrice = "low_delivery_price";
        public const string FarAwayDistance = "far_away_distance";
        public const string ClientRequestedCancellation = "client_requested_cancellation";
        public const string DoNotWishOrderDelivery = "do_not_wish_order_delivery";

        public const string Other = "other";*/

        public OrderCancellationReason CancellationReason { get; set; }

        public string OtherCancellationReason { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime CancellationTime { get; set; }
    }
}
