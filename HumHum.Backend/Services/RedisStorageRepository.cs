using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class RedisStorageRepository : IRedisStorageRepository
    {
        private readonly IRedisDatabaseRepository redis;
        private readonly ILogger<RedisStorageRepository> logger;

        public RedisStorageRepository(IRedisDatabaseRepository redis, ILogger<RedisStorageRepository> logger)
        {
            this.redis = redis;
            this.logger = logger;
        }

        public async Task<decimal?> GetDecimalAsync(string key)
        {
            string decimalValue = await GetRedisValueAsync(key, "");

            if (string.IsNullOrWhiteSpace(decimalValue))
            {
                return null;
            }

            return decimal.Parse(decimalValue, CultureInfo.InvariantCulture);
        }

        public async Task<bool> SetDecimalAsync(string key, decimal decimalValue, TimeSpan? expiry = null)
        {
            string farePercentage = decimalValue.ToString(CultureInfo.InvariantCulture);

            return await SetRedisValueAsync(key, (RedisValue)farePercentage, expiry);
        }

        public async Task<DateTime?> GetDateTimeAsync(string key)
        {
            string date = await GetRedisValueAsync(key, "");

            if (string.IsNullOrWhiteSpace(date))
            {
                return null;
            }

            var dateValue = DateTime.ParseExact(date, "s", CultureInfo.InvariantCulture);

            return dateValue;
        }

        public async Task<bool> SetDateTimeAsync(string key, DateTime? dateTimeValue, TimeSpan? expiry = null)
        {
            return await SetRedisValueAsync(key, dateTimeValue.ToRedisValue(), expiry);
        }

        public async Task<RedisValue> GetRedisValueAsync(string key, RedisValue defaultValue)
        {
            try
            {
                var value = await redis.Database.StringGetAsync(key);

                return value.IsNull ? defaultValue : value;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SetSettingsValue, ex, "Failed to get value with {0}", key);
            }

            return defaultValue;
        }

        public async Task<IDictionary<RedisKey, RedisValue>> GetRedisValuesAsync(params RedisKey[] keys)
        {
            try
            {
                RedisValue[] values = await redis.Database.StringGetAsync(keys);

                return new Dictionary<RedisKey, RedisValue>(values.Select((value, index) => KeyValuePair.Create(keys[index], value)));
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SetSettingsValue, ex, "Failed to get values");
            }

            return null;
        }

        public async Task<bool> SetRedisValueAsync(string key, RedisValue value, TimeSpan? expiry = null)
        {
            try
            {
                return await redis.Database.StringSetAsync(key, value, expiry);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SetSettingsValue, ex, "Failed to set value with {0}", key);
            }

            return false;
        }

        public async Task<bool> SetRedisValuesAsync(KeyValuePair<RedisKey, RedisValue>[] values)
        {
            try
            {
                return await redis.Database.StringSetAsync(values);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SetSettingsValue, ex, "Failed to set values");
            }

            return false;
        }

        public async Task<SortedSet<string>> GetValuesAsync(string key)
        {
            try
            {
                string valuesJson = await redis.Database.StringGetAsync(key);

                return await JsonConvertUtils.DeserializeAsync<SortedSet<string>>(valuesJson);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SetSettingsValue, ex, "Failed to get values with {0}", key);
            }

            return null;
        }

        public async Task<bool> SetValuesAsync(string key, SortedSet<string> values, TimeSpan? expiry = null)
        {
            try
            {
                string valuesJson = await JsonConvertUtils.SerializeAsync(values);

                return await redis.Database.StringSetAsync(key, valuesJson, expiry);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SetSettingsValue, ex, "Failed to set values with {0}", key);
            }

            return false;
        }

        public async Task<bool> DeleteAsync(string key)
        {
            try
            {
                return await redis.Database.KeyDeleteAsync(key);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SetSettingsValue, ex, "Failed to set values with {0}", key);
            }

            return false;
        }

        public async Task<T> GetValueAsync<T>(string key)
        {
            try
            {
                string valuesJson = await GetRedisValueAsync(key, RedisValue.Null);

                return await JsonConvertUtils.DeserializeAsync<T>(valuesJson);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SetSettingsValue, ex, "Failed to get value with {0}", key);
            }

            return default;
        }

        public async Task<bool> SetValueAsync<T>(string key, T value, TimeSpan? expiry = null)
        {
            try
            {
                string valuesJson = await JsonConvertUtils.SerializeAsync(value);

                return await SetRedisValueAsync(key, valuesJson, expiry);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.SetSettingsValue, ex, "Failed to set values with {0}", key);
            }

            return false;
        }
    }
}
