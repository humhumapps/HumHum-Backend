namespace HumHum.Backend.ApiModels.TransportGeneralAuthority.Orders
{
    public class TGAOrderRegistration
    {
        public string VehicleSequenceNumber { get; set; }

        public string DriverIdentityNumber { get; set; }

        public string TripNumber { get; set; }

        public double DepartureLatitude { get; set; }

        public double DepartureLongitude { get; set; }

        public double ExpectedDestinationLatitude { get; set; }

        public double ExpectedDestinationLongitude { get; set; }

        public string DepartedWhen { get; set; }
    }
}
