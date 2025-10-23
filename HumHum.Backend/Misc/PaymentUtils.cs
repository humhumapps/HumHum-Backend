using HumHum.Backend.DataModels;
using System;

namespace HumHum.Backend.Misc
{
    public static class PaymentUtils
    {
        public static PaymentMethod GetPaymentMethod(string cardBrand)
        {
            if (!string.IsNullOrWhiteSpace(cardBrand))
            {
                if (cardBrand.Contains("visa", StringComparison.InvariantCultureIgnoreCase))
                {
                    return PaymentMethod.Visa;
                }
                else if (cardBrand.Contains("master", StringComparison.InvariantCultureIgnoreCase))
                {
                    return PaymentMethod.Mastercard;
                }
                else if (cardBrand.Contains("mada", StringComparison.InvariantCultureIgnoreCase))
                {
                    return PaymentMethod.Mada;
                }
                else if (cardBrand.Contains("apple", StringComparison.InvariantCultureIgnoreCase))
                {
                    return PaymentMethod.ApplePay;
                }
                else if (cardBrand.Contains("stc", StringComparison.InvariantCultureIgnoreCase))
                {
                    return PaymentMethod.StcPay;
                }
            }

            return PaymentMethod.CreditCard;
        }

        public static string GetPaymentMethodText(string cardBrand, PaymentMethod paymentMethod)
        {
            if (!string.IsNullOrWhiteSpace(cardBrand))
            {
                if (cardBrand.Contains("visa", StringComparison.InvariantCultureIgnoreCase))
                {
                    return "visa";
                }
                else if (cardBrand.Contains("master", StringComparison.InvariantCultureIgnoreCase))
                {
                    return "mastercard";
                }
                else if (cardBrand.Contains("mada", StringComparison.InvariantCultureIgnoreCase))
                {
                    return "mada";
                }
                else if (cardBrand.Contains("apple", StringComparison.InvariantCultureIgnoreCase))
                {
                    return "applePay";
                }
                else if (cardBrand.Contains("stc", StringComparison.InvariantCultureIgnoreCase))
                {
                    return "stcPay";
                }
                else
                {
                    return "creditCard";
                }
            }

            return "";
        }
    }
}
