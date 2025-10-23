using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;

namespace HumHum.Backend.ApiModels.Grubtech.Orders
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum GrubtechPaymentStatus
    {
        [EnumMember(Value = "PREPAID")]
        Prepaid,
        [EnumMember(Value = "UNPAID")]
        Unpaid
    }
}
