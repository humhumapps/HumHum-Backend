using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;

namespace HumHum.Backend.ApiModels.Grubtech.Orders
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum GrubtechOrderType
    {
        [EnumMember(Value = "DELIVERY_BY_FOOD_AGGREGATOR")]
        DeliveryByFoodAggregator,
        [EnumMember(Value = "DELIVERY_BY_RESTAURANT")]
        DeliveryByRestaurant,
        [EnumMember(Value = "DINE_IN")]
        DineIn,
        [EnumMember(Value = "PICK_UP")]
        PickUp
    }
}
