using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Admins.Captains
{
    [BsonIgnoreExtraElements]
    public class CaptainSupportTicketInfoViewModel
    {
        public ObjectId Id { get; set; }

        public ObjectId CaptainId { get; set; }

        public SupportTicketStatus Status { get; set; }
    }
}
