using HumHum.Backend.Models;
using MongoDB.Bson.Serialization.Attributes;

namespace HumHum.Backend.DataModels
{
    [BsonKnownTypes(typeof(UrwayPaymentReponse), typeof(STCPayoutDetails))]
    public class PaymentGatewayResponse
    {
    }
}
