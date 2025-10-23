using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;

namespace HumHum.Backend.ApiModels.Grubtech.Orders
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum GrubtechDiscountType
    {
        [EnumMember(Value = "PROMOTION")]
        Promotion,
        [EnumMember(Value = "VOUCHER")]
        Voucher
    }
}
