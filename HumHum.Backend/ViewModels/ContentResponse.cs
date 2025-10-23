using System.Collections.Generic;

namespace HumHum.Backend.ViewModels
{
    public class ContentResponse
    {
        public bool Result { get; set; }

        public IDictionary<string, string> Errors { get; set; }

        public string Url { get; set; }
    }
}
