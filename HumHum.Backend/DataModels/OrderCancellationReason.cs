using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.DataModels
{
    [BsonKnownTypes(typeof(CaptainOrderCancellationReason), typeof(ClientOrderCancellationReason))]
    public class OrderCancellationReason : DatabaseDocument
    {
    }
}
