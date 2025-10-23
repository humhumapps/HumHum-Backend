namespace HumHum.Backend.ApiModels.Essaly
{
    public class EssalyApiResponseData<T>
    {
        public T Response { get; set; }

        public string Message { get; set; }
    }
}
