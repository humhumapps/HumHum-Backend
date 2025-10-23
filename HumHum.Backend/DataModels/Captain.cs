using HumHum.Backend.Attributes;
using HumHum.Backend.Extensions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver.GeoJsonObjectModel;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;

namespace HumHum.Backend.DataModels
{
    [Collection("Captains")]
    public class Captain : DatabaseDocument
    {
        public const string MobileNumberUniqueIndex = "captain_mobile_number_unique_index";
        public const string EmailUniqueIndex = "captain_email_unique_index";
        public const string IdNumberUniqueIndex = "captain_id_number_unique_index";

        public ObjectId CityId { get; set; }

        public ObjectId? CompanyId { get; set; }

        public ObjectId? EmployeeId { get; set; }

        public List<ObjectId> CurrentOrders { get; set; }

        public string Name { get; set; }

        public Gender Gender { get; set; }

        public string MobileNumber { get; set; }

        public string Email { get; set; }

        [JsonIgnore]
        public DateTime? Birthdate { get; set; }

        [JsonIgnore]
        public string Password { get; set; }

        public decimal Wallet { get; set; }

        public int OrdersCount { get; set; }

        public double Rating { get; set; }

        public bool Availability { get; set; }

        public string ProfilePhoto { get; set; }

        public GeoJsonPoint<GeoJson2DGeographicCoordinates> Location { get; set; }

        [JsonIgnore]
        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime? LastLocationUpdate { get; set; }

        [JsonIgnore]
        public bool VerifiedMobileNumber { get; set; }

        [JsonIgnore]
        public string IdNumber { get; set; }

        [JsonIgnore]
        public CaptainLicenseType? LicenseType { get; set; }

        public string SequenceNumber { get; set; }

        [JsonIgnore]
        public VehicleType VehicleType { get; set; }

        [JsonIgnore]
        public string VehicleNumber { get; set; }

        [JsonIgnore]
        public string LicensePlateLetters { get; set; }

        [JsonIgnore]
        public string LicensePlateNumbers { get; set; }

        [JsonIgnore]
        public VehicleBrandData VehicleBrandData { get; set; }

        [JsonIgnore]
        public VehicleLicenseType? VehicleLicenseType { get; set; }

        [JsonIgnore]
        public List<CaptainDocument> Documents { get; set; } = new List<CaptainDocument>();

        [JsonIgnore]
        public AccountStatus AccountStatus { get; set; }

        [JsonIgnore]
        public DeviceType DeviceType { get; set; }

        public ObjectId? Uid { get; set; }

        [JsonIgnore]
        public string Token { get; set; }

        [JsonIgnore]
        public string Language { get; set; }

        public bool EnableNotifications { get; set; }

        public bool IsFreezed { get; set; }

        public bool HasSalary { get; set; }

        public decimal Salary { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime RegistrationDate { get; set; }

        [JsonIgnore]
        public bool SentDataToTGA { get; set; }

        [JsonIgnore]
        public DateTime? SentToTGADate { get; set; }

        [JsonIgnore]
        public bool SentVehicleDataToTGA { get; set; }

        [JsonIgnore]
        public DateTime? SentVehicleDataToTGADate { get; set; }

        [JsonIgnore]
        public bool DeletedDataFromTGA { get; set; }

        [JsonIgnore]
        public DateTime? DeletedDataFromTGADate { get; set; }

        [JsonIgnore]
        public bool DeletedVehicleDataFromTGA { get; set; }

        [JsonIgnore]
        public DateTime? DeletedVehicleDataFromTGADate { get; set; }

        [JsonIgnore]
        public DateTime? CreatedAtCITCDate { get; set; }

        [JsonIgnore]
        public DateTime? UpdatedAtCITCDate { get; set; }

        public string CITCReferenceCode { get; set; }

        public string CITCRegionId { get; set; }

        public string CITCCityId { get; set; }

        public string CITCIdentityTypeId { get; set; }

        public string CITCCarTypeId { get; set; }

        public string CITCCarNumber { get; set; }

        public static string GetCITCVehicleNumber(string numbersVehicleNumber, string lettersVehicleNumber)
        {
            char[] arabicNumbers = new char[] { '٠', '١', '٢', '٣', '٤', '٥', '٦', '٧', '٨', '٩' };
            char[] englishNumbers = new char[] { '0', '1', '2', '3', '4', '5', '6', '7', '8', '9' };

            StringBuilder numbersStringBuilder = new StringBuilder(numbersVehicleNumber.RemoveWhitespaces());

            for (int i = 0; i < numbersStringBuilder.Length; i++)
            {
                int index = Array.IndexOf(arabicNumbers, numbersStringBuilder[i]);

                if (index != -1)
                {
                    numbersStringBuilder[i] = englishNumbers[index];
                }
            }

            string finalNumbersVehicleNumber = numbersStringBuilder.ToString();

            char[] arabicLetters = new char[] { 'ا', 'ب', 'ح', 'د', 'ر', 'س', 'ص', 'ط', 'ع', 'ق', 'ك', 'ل', 'م', 'ن', 'ه', 'و', 'ى' };
            char[] englishLetters = new char[] { 'A', 'B', 'J', 'D', 'R', 'S', 'X', 'T', 'E', 'G', 'K', 'L', 'Z', 'N', 'H', 'U', 'V' };

            StringBuilder lettersStringBuilder = new StringBuilder(lettersVehicleNumber.RemoveWhitespaces());

            for (int i = 0; i < lettersStringBuilder.Length; i++)
            {
                int index = Array.IndexOf(arabicLetters, lettersStringBuilder[i]);

                if (index != -1)
                {
                    lettersStringBuilder[i] = englishLetters[index];
                }
            }

            string finalLettersVehicleNumber = lettersStringBuilder.ToString().ToUpperInvariant();

            return $"{finalNumbersVehicleNumber}{finalLettersVehicleNumber}";
        }
    }
}
