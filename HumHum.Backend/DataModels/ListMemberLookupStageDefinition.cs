using MongoDB.Driver;

namespace HumHum.Backend.DataModels
{
    public class ListMemberLookupStageDefinition<TResult>
    {
        public string InnerCollectionName { get; set; }

        public string OuterKey { get; set; }

        public string InnerKey { get; set; }

        public FieldDefinition<TResult> ResultField { get; set; }
    }
}
