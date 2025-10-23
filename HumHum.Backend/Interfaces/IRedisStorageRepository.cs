using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HumHum.Backend.Interfaces
{
    public interface IRedisStorageRepository
    {
        Task<decimal?> GetDecimalAsync(string key);

        Task<bool> SetDecimalAsync(string key, decimal decimalValue, TimeSpan? expiry = null);

        Task<DateTime?> GetDateTimeAsync(string key);

        Task<bool> SetDateTimeAsync(string key, DateTime? dateTimeValue, TimeSpan? expiry = null);

        Task<RedisValue> GetRedisValueAsync(string key, RedisValue defaultValue);

        Task<IDictionary<RedisKey, RedisValue>> GetRedisValuesAsync(params RedisKey[] keys);

        Task<bool> SetRedisValueAsync(string key, RedisValue value, TimeSpan? expiry = null);

        Task<bool> SetRedisValuesAsync(KeyValuePair<RedisKey, RedisValue>[] values);

        Task<SortedSet<string>> GetValuesAsync(string key);

        Task<bool> SetValuesAsync(string key, SortedSet<string> values, TimeSpan? expiry = null);

        Task<T> GetValueAsync<T>(string key);

        Task<bool> SetValueAsync<T>(string key, T value, TimeSpan? expiry = null);

        Task<bool> DeleteAsync(string key);
    }
}
