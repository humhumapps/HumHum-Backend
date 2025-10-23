using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;

namespace HumHum.Backend.ApiModels.Grubtech.Menus
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum GrubtechItemAvailability
    {
        [EnumMember(Value = "AVAILABLE")]
        Available,
        [EnumMember(Value = "UNAVAILABLE")]
        Unavailable,
        [EnumMember(Value = "HIDDEN")]
        Hidden
    }
}
