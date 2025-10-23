using HumHum.Backend.Attributes;
using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Captains.Orders
{
    public class CaptainRateModel
    {
        [DatabaseObjectId(true, ErrorMessage = "errorOrderNotFound")]
        public string OrderId { get; set; }

        [Required(ErrorMessage = "errorClientRatingRequired")]
        [Range(1, 5, ErrorMessage = "errorInvalidRating")]
        public int Rating { get; set; }

        public string Comment { get; set; }
    }
}
