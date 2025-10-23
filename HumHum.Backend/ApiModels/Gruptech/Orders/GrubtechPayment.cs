using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Grubtech.Orders
{
    public class GrubtechPayment
    {
        public GrubtechPaymentStatus Status { get; set; }

        public GrubtechPaymentMethod Method { get; set; }

        public GrubtechCharges Charges { get; set; }

        public List<GrubtechDiscount> Discounts { get; set; }

        public GrubtechTax Tax { get; set; }

        public GrubtechPaymentSettlement Settlements { get; set; }

        public GrubtechLoyaltyPoints LoyaltyPoints { get; set; }
    }
}
