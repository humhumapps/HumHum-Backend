using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;

namespace HumHum.Backend.ApiModels.Grubtech.Menus
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum GrubtechItemClassification
    {
        [EnumMember(Value = "VEG")]
        Veg,
        [EnumMember(Value = "NON_VEG")]
        NonVeg,
        [EnumMember(Value = "EGG")]
        Egg,
        [EnumMember(Value = "NON_ALCOHOLIC")]
        NonAlcoholic,
        [EnumMember(Value = "ALCOHOLIC")]
        Alcoholic
    }
}
