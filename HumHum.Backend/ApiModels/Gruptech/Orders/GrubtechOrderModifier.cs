namespace HumHum.Backend.ApiModels.Grubtech.Orders
{
    public class GrubtechOrderModifier
    {
        public string Id { get; set; }

        public int Quantity { get; set; }

        public GrubtechPrice Price { get; set; }
    }
}
