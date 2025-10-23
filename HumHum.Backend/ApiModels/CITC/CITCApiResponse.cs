using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.CITC
{
    public class CITCApiResponse<T>
    {
        public bool Status { get; set; }

        public List<int> ErrorCodes { get; set; }

        public T Data { get; set; }
    }
}
