using StackExchange.Redis;
using System;
using System.Globalization;

namespace HumHum.Backend.Extensions
{
    public static class DateTimeExtensions
    {
        public static DateTime GetDayEnd(this DateTime dateTime)
        {
            return new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, 23, 59, 59, 999, 999, dateTime.Kind);
        }

        public static DateTime ConvertTimeFromUtc(this DateTime dateTime, string timeZoneIdentifier)
        {
            TimeZoneInfo timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneIdentifier);

            return TimeZoneInfo.ConvertTimeFromUtc(dateTime, timeZone);
        }

        public static DateTime ConvertTimeToUtc(this DateTime dateTime, string timeZoneIdentifier)
        {
            TimeZoneInfo timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneIdentifier);

            return TimeZoneInfo.ConvertTimeToUtc(dateTime, timeZone);
        }

        public static RedisValue ToRedisValue(this DateTime? dateTime)
        {
            string date = dateTime.HasValue ? dateTime.Value.ToString("s", CultureInfo.InvariantCulture) : "";

            return date;
        }

        public static DateTime SetTimeZone(this DateTime dateTime, string timeZoneIdentifier)
        {
            DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified);

            TimeZoneInfo timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneIdentifier);

            return new DateTimeOffset(dateTime, timeZone.BaseUtcOffset).DateTime;
        }
    }
}
