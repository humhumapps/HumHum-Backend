using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;

namespace HumHum.Backend.ApiModels.Grubtech.Menus
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum GrubtechItemBackgroundType
    {
        [EnumMember(Value = "IMAGE")]
        Image,
        [EnumMember(Value = "SOLID_COLOR")]
        SolidColor
    }
}
