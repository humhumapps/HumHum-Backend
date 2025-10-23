using StackExchange.Redis;
using System.Globalization;

namespace HumHum.Backend.Extensions
{
    public static class DecimalExtensions
    {
        public static RedisValue ToRedisValue(this decimal value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
