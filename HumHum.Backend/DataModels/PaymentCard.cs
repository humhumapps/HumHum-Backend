namespace HumHum.Backend.DataModels
{
    public class PaymentCard
    {
        public string Bin { get; set; }

        public string BinCountry { get; set; }

        public string Last4Digits { get; set; }

        public string Holder { get; set; }

        public string ExpiryMonth { get; set; }

        public string ExpiryYear { get; set; }
    }
}
