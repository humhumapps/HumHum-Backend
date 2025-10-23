using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;

namespace HumHum.Backend.ApiModels.Grubtech.Orders
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum GrubtechPaymentMethod
    {
        [EnumMember(Value = "CASH")]
        Cash,
        [EnumMember(Value = "CARD")]
        Card,
        [EnumMember(Value = "PREPAID")]
        Prepaid,
        [EnumMember(Value = "LOYALTY_POINTS")]
        LoyaltyPoint,
        [EnumMember(Value = "VOUCHER")]
        Voucher
    }
}
