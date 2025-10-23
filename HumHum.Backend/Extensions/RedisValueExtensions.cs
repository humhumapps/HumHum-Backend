using StackExchange.Redis;
using System;
using System.Globalization;

namespace HumHum.Backend.Extensions
{
    public static class RedisValueExtensions
    {
        public static RedisValue GetValueOrDefault(this RedisValue redisValue, RedisValue defaultValue)
        {
            return redisValue.IsNull ? defaultValue : redisValue;
        }

        public static decimal GetDecimalValueOrDefault(this RedisValue redisValue, decimal defaultValue)
        {
            bool result = decimal.TryParse(redisValue, CultureInfo.InvariantCulture, out decimal value);

            if (result)
            {
                return value;
            }
            else
            {
                return defaultValue;
            }
        }

        public static DateTime? GetDateTimeValueOrDefault(this RedisValue redisValue, DateTime? defaultValue, string format = "s", CultureInfo culture = null)
        {
            if (string.IsNullOrWhiteSpace(redisValue))
            {
                return defaultValue;
            }

            bool result = DateTime.TryParseExact(redisValue, format, culture ?? CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dateValue);

            return result ? dateValue : defaultValue;
        }
    }
}
