namespace HumHum.Backend.Models
{
    public class ImportProductsResult
    {
        public bool Result { get; set; }

        public string ErrorMessage { get; set; }

        public string FieldName { get; set; }
    }
}
