using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Essaly.Clients
{
    public class EssalyCreateClientsResponse
    {
        public string Message { get; set; }

        public List<EssalySavedClient> Response { get; set; }
    }
}
