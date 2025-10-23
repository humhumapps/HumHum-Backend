using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Clients.Orders
{
    public class ClientRateModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorOrderNotFound")]
        public string OrderId { get; set; }

        [Required(ErrorMessage = "errorCaptainRatingRequired")]
        [Range(1, 5, ErrorMessage = "errorInvalidRating")]
        public int CaptainRating { get; set; }

        public string CaptainComment { get; set; }

        public int? StoreRating { get; set; }

        public string StoreComment { get; set; }
    }
}
