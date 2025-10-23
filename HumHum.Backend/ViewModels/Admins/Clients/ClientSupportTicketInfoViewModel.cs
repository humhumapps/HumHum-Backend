using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.ViewModels.Admins.Clients
{
    [BsonIgnoreExtraElements]
    public class ClientSupportTicketInfoViewModel
    {
        public ObjectId Id { get; set; }

        public ObjectId ClientId { get; set; }

        public SupportTicketStatus Status { get; set; }
    }
}
