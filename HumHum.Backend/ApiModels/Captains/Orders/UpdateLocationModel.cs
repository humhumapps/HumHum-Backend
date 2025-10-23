using System.ComponentModel.DataAnnotations;

namespace HumHum.Backend.ApiModels.Captains.Orders
{
    public class UpdateLocationModel
    {
        [Required(ErrorMessage = "errorInvalidInput")]
        [Range(-90d, 90d, ErrorMessage = "errorInvalidInput")]
        public double Latitude { get; set; }

        [Required(ErrorMessage = "errorInvalidInput")]
        [Range(-180d, 180d, ErrorMessage = "errorInvalidInput")]
        public double Longitude { get; set; }
    }
}
