using HumHum.Backend.DataModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;

namespace HumHum.Backend.ApiModels.CITC.Orders
{
    [BsonIgnoreExtraElements]
    public class CITCOrderInfo
    {
        public ObjectId Id { get; set; }

        public ObjectId? CaptainId { get; set; }

        public CITCCaptainInfo Captain { get; set; }

        public ObjectId? StoreId { get; set; }

        public CITCStoreInfo Store { get; set; }

        public ObjectId MainCategory { get; set; }

        public CITCStoreCategoryInfo StoreCategory { get; set; }

        public string SerialNumber { get; set; }

        public DefinedLocation PickUpLocation { get; set; }

        public DefinedLocation DropOffLocation { get; set; }

        public DateTime StartTime { get; set; }

        public DateTime? ConfirmationTime { get; set; }

        public DateTime? AcceptanceTime { get; set; }
    }

    [BsonIgnoreExtraElements]
    public record CITCCaptainInfo
    {
        public ObjectId Id { get; set; }

        public string CITCReferenceCode { get; set; }

        public string CITCRegionId { get; set; }

        public string CITCCityId { get; set; }
    }

    [BsonIgnoreExtraElements]
    public record CITCStoreInfo
    {
        public ObjectId Id { get; set; }

        public List<ObjectId> Categories { get; set; }
    }

    [BsonIgnoreExtraElements]
    public record CITCStoreCategoryInfo
    {
        public ObjectId Id { get; set; }

        public string CITCAuthorityId { get; set; }

        public string CITCCategoryId { get; set; }
    }
}
