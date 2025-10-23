using MongoDB.Bson;

namespace HumHum.Backend.DataModels
{
    public class DeletionReason : DatabaseDocument
    {
        public ObjectId? DeletionReasonCategory { get; set; }

        public string ArabicName { get; set; }

        public string EnglishName { get; set; }

        public string OtherDeletionReason { get; set; }
    }
}
