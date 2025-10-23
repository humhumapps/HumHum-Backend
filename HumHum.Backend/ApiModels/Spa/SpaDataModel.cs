using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Spa
{
    public class SpaDataModel
    {
        public SpaStatistics Statistics { get; set; }

        public List<SpaOrderInfo> Orders { get; set; }

        public List<SpaCaptainInfo> Captains { get; set; }
    }
}
