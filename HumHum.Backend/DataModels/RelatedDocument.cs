using System;

namespace HumHum.Backend.DataModels
{
    public class RelatedDocument
    {
        public Type Type { get; set; }

        public string ForeignKey { get; set; }
    }
}
