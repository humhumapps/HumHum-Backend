using HumHum.Backend.Attributes;
using MongoDB.Bson;

namespace HumHum.Backend.DataModels
{
    [Collection("CaptainsPaymentsCards")]
    public class CaptainPaymentCard : DatabaseDocument
    {
        public ObjectId CaptainId { get; set; }

        public PaymentMethod PaymentMethod { get; set; }

        public string RegistrationId { get; set; }

        public string Bin { get; set; }

        public string BinCountry { get; set; }

        public string Last4Digits { get; set; }

        public string Holder { get; set; }

        public string ExpiryMonth { get; set; }

        public string ExpiryYear { get; set; }
    }
}
