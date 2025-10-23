namespace HumHum.Backend.ApiModels.CITC.Captains
{
    public class CITCSavedCaptain
    {
        public string ReferenceCode { get; set; }

        public string IdentityTypeId { get; set; }

        public string IdNumber { get; set; }

        public string DateOfBirth { get; set; }

        public string RegistrationDate { get; set; }

        public string Mobile { get; set; }

        public string RegionId { get; set; }

        public string CityId { get; set; }

        public string CarTypeId { get; set; }

        public string CarNumber { get; set; }

        public int VehicleSequenceNumber { get; set; }
    }
}
