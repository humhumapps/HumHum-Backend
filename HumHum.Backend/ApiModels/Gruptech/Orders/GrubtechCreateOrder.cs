using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Grubtech.Orders
{
    public class GrubtechCreateOrder
    {
        public string Id { get; set; }

        public string StoreId { get; set; }

        public string DisplayId { get; set; }

        public GrubtechOrderType Type { get; set; }

        public string Instructions { get; set; }

        public GrubtechOrderDelivery Delivery { get; set; }

        public GrubtechCustomer Customer { get; set; }

        public List<GrubtechOrderItem> Items { get; set; }

        public GrubtechPayment Payment { get; set; }

        public GrubtechScheduledOrder ScheduledOrder { get; set; }

        public string Status { get; set; }

        public string PlacedAt { get; set; }
    }
}
