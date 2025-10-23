using HumHum.Backend.DataModels;
using HumHum.Backend.ViewModels.Admins.Captains;
using HumHum.Backend.ViewModels.Shared.Orders;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver.GeoJsonObjectModel;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Shared.Captains
{
    [BsonIgnoreExtraElements]
    public class CaptainViewModel
    {
        public ObjectId Id { get; set; }

        public ObjectId CityId { get; set; }

        public City City { get; set; }

        public ObjectId? CompanyId { get; set; }

        public CompanyViewModel Company { get; set; }

        public ObjectId? EmployeeId { get; set; }

        public EmployeeViewModel Employee { get; set; }

        public List<ObjectId> CurrentOrders { get; set; }

        public string Name { get; set; }

        public Gender Gender { get; set; }

        public string MobileNumber { get; set; }

        public string Email { get; set; }

        public DateTime? Birthdate { get; set; }

        public decimal Wallet { get; set; }

        public int OrdersCount { get; set; }

        public double Rating { get; set; }

        public bool Availability { get; set; }

        public string ProfilePhoto { get; set; }

        public GeoJsonPoint<GeoJson2DGeographicCoordinates> Location { get; set; }

        public string IdNumber { get; set; }

        public CaptainLicenseType? LicenseType { get; set; }

        public string SequenceNumber { get; set; }

        public VehicleType VehicleType { get; set; }

        public string VehicleNumber { get; set; }

        public string LicensePlateLetters { get; set; }

        public string LicensePlateNumbers { get; set; }

        public VehicleBrandData VehicleBrandData { get; set; }

        public VehicleLicenseType? VehicleLicenseType { get; set; }

        public AccountStatus AccountStatus { get; set; }

        public DeviceType DeviceType { get; set; }

        public List<CaptainDocumentViewModel> Documents { get; set; } = new List<CaptainDocumentViewModel>();

        public List<OrderInfoViewModel> Orders { get; set; }

        public List<CaptainSupportTicketInfoViewModel> SupportTickets { get; set; }

        public ObjectId? Uid { get; set; }

        public bool HasSalary { get; set; }

        public decimal Salary { get; set; }

        public DateTime RegistrationDate { get; set; }

        public bool SentDataToTGA { get; set; }

        public DateTime? SentToTGADate { get; set; }

        public bool SentVehicleDataToTGA { get; set; }

        public DateTime? SentVehicleDataToTGADate { get; set; }

        public bool DeletedDataFromTGA { get; set; }

        public DateTime? DeletedDataFromTGADate { get; set; }

        public bool DeletedVehicleDataFromTGA { get; set; }

        public DateTime? DeletedVehicleDataFromTGADate { get; set; }

        public DateTime? CreatedAtCITCDate { get; set; }

        public DateTime? UpdatedAtCITCDate { get; set; }

        public string CITCReferenceCode { get; set; }

        public string CITCRegionId { get; set; }

        public string CITCCityId { get; set; }

        public string CITCIdentityTypeId { get; set; }

        public string CITCCarTypeId { get; set; }

        public string CITCCarNumber { get; set; }
    }

    [BsonIgnoreExtraElements]
    public class CaptainDocumentViewModel
    {
        public ObjectId CategoryId { get; set; }

        public CaptainDocumentCategory DocumentCategory { get; set; }

        public string DocumentFileName { get; set; }

        public string DocumentFileUrl { get; set; }
    }

    [BsonIgnoreExtraElements]
    public class CompanyViewModel
    {
        public ObjectId Id { get; set; }

        public string Name { get; set; }
    }

    [BsonIgnoreExtraElements]
    public class EmployeeViewModel
    {
        public ObjectId Id { get; set; }

        public string Name { get; set; }
    }
}
