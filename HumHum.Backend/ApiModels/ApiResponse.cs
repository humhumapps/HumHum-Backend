using System.Collections.Generic;

namespace HumHum.Backend.ApiModels
{
    public class ApiResponse
    {
        public bool Error { get; set; }

        public int Code { get; set; }

        public List<string> Messages { get; set; }

        public object Data { get; set; }

        public object ArrayData { get; set; }

        public Dictionary<string, object> Values { get; set; }
    }
}
