using HumHum.Backend.Attributes;
using System.Collections.Generic;

namespace HumHum.Backend.DataModels
{
    [Collection("VehiclesBrands")]
    public class VehicleBrand : DatabaseDocument
    {
        public const string NameUniqueIndex = "vehicles_brands_name_unique_index";

        public string Name { get; set; }

        public List<VehicleModel> Models { get; set; }
    }
}
