using HumHum.Backend.Interfaces;

namespace HumHum.Backend.DataModels
{
    public class LookupStageDefinition<TOuter> where TOuter : IDocument
    {
        public string InnerCollectionName { get; set; }

        public string OuterKey { get; set; }

        public string InnerKey { get; set; }

        public string ResultField { get; set; }
    }
}
