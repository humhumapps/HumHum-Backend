using System.Net;

namespace HumHum.Backend.Extensions
{
    public static class HttpStatusCodeExtensions
    {
        public static bool IsSuccessStatusCode(this HttpStatusCode statusCode) => statusCode >= HttpStatusCode.OK && statusCode < HttpStatusCode.Ambiguous;
    }
}
