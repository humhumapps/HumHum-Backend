using HumHum.Backend.DataModels;
using HumHum.Backend.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;

namespace HumHum.Backend.Misc
{
    public class PaymentDetailsConverter : JsonConverter<PaymentDetails>
    {
        public override PaymentDetails ReadJson(JsonReader reader, Type objectType, PaymentDetails existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.StartObject)
            {
                JObject item = JObject.Load(reader);

                PaymentDetails paymentDetails = new PaymentDetails()
                {
                    PaymentMethod = item.ContainsKey("PaymentMethod") ? (PaymentMethod?)item["PaymentMethod"].Value<int?>() : null,
                    PaymentGateway = (PaymentGateway)item["PaymentGateway"].Value<int>(),
                    PaymentTime = item["PaymentTime"].Value<DateTime>()
                };

                if (paymentDetails.PaymentGateway == PaymentGateway.URWay)
                {
                    paymentDetails.PaymentGatewayResponse = item["PaymentGatewayResponse"].ToObject<UrwayPaymentReponse>();
                }
                else
                {
                    paymentDetails.PaymentGatewayResponse = item["PaymentGatewayResponse"].ToObject<STCPayoutDetails>();
                }

                return paymentDetails;
            }

            return null;
        }

        public override bool CanWrite => false;

        public override void WriteJson(JsonWriter writer, PaymentDetails value, JsonSerializer serializer)
        {
            throw new NotImplementedException();
        }
    }
}
