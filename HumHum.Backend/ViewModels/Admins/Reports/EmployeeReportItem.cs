using HumHum.Backend.DataModels;
using HumHum.Backend.ViewModels.Admins.Employees;
using HumHum.Backend.ViewModels.Admins.Stores;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Collections.Generic;

namespace HumHum.Backend.ViewModels.Admins.Reports
{
    [BsonIgnoreExtraElements]
    public class EmployeeReportItem
    {
        public ObjectId Id { get; set; }

        public string Username { get; set; }

        public string Name { get; set; }

        public string MobileNumber { get; set; }

        public string Email { get; set; }

        public List<EmployeePermission> Permissions { get; set; }

        public string ProfilePhoto { get; set; }

        public AccountStatus AccountStatus { get; set; }

        public DeviceType DeviceType { get; set; }

        public ObjectId? Uid { get; set; }

        public List<EmployeeBranch> Branches { get; set; }

        public List<StoreDataViewModel> Stores { get; set; }
    }
}
