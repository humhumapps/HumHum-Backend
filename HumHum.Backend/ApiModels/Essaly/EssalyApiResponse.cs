namespace HumHum.Backend.ApiModels.Essaly
{
    public class EssalyApiResponse<T>
    {
        public bool Success { get; set; }

        public T Data { get; set; }
    }
}
