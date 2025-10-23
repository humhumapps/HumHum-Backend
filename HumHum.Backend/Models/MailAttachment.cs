using System.IO;

namespace HumHum.Backend.Models
{
    public class MailAttachment
    {
        public string FileName { get; set; }

        public string ContentType { get; set; }

        public MemoryStream FileContent { get; set; }
    }
}
