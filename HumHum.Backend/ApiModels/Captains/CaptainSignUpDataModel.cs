using HumHum.Backend.DataModels;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Captains
{
    public class CaptainSignUpDataModel
	{
		public List<City> Cities { get; set; }

		public List<CaptainDocumentCategory> DocumentsCategories { get; set; }

		public List<VehicleBrand> VehiclesBrands { get; set; }

    }
}
