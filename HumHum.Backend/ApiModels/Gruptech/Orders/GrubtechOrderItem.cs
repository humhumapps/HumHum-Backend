using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.Grubtech.Orders
{
    public class GrubtechOrderItem
    {
        public string Id { get; set; }

        public int Quantity { get; set; }

        public GrubtechPrice Price { get; set; }

        public List<GrubtechOrderModifier> Modifiers { get; set; }
    }
}
