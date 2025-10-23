using HumHum.Backend.Attributes;
using System;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.DataModels
{
    [Collection("ApiKeys")]
    public class ApiKey : DatabaseDocument
    {
        public const string KeyUniqueIndex = "api_key_unique_index";

        public string Key { get; set; }

        public string Name { get; set; }

        public string Role { get; set; }

        public DateTime CreationDate { get; set; }

        public static string GetRoleString(string role)
        {
            return role == Global.GrubtechApiKeyRole ? "Grubtech" : "Essaly";
        }
    }
}
