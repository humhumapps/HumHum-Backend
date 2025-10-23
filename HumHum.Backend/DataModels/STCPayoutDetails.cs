using HumHum.Backend.ApiModels.Shared.Payments;
using MongoDB.Bson;

namespace HumHum.Backend.DataModels
{
    public class STCPayoutDetails : PaymentGatewayResponse
    {
        public ObjectId Id { get; set; }

        public string PaymentOrderReference { get; set; }

        public PaymentInquiryResponse PaymentInquiryResponse { get; set; }
    }
}
