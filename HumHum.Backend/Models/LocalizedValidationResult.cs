using System.Collections.Generic;

namespace HumHum.Backend.Models
{
    public class LocalizedValidationResult
    {
        public bool Result { get; set; }

        public Dictionary<string, string> Errors { get; set; }
    }
}
