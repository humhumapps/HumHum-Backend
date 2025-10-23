using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;

namespace HumHum.Backend.ApiModels.Grubtech.Menus
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum GrubtechItemType
    {
        [EnumMember(Value = "ITEM")]
        Item,
        [EnumMember(Value = "MODIFIER")]
        Modifier
    }
}
