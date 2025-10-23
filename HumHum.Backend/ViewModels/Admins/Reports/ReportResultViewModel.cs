using System.IO;

namespace HumHum.Backend.ViewModels.Admins.Reports
{
    public class ReportResultViewModel
    {
        public string Title { get; set; }

        public string FileName { get; set; }

        public string MimeType { get; set; }

        public MemoryStream File { get; set; }
    }
}
