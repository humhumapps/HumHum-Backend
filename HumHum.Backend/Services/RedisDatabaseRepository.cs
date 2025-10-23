using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System;

namespace HumHum.Backend.Services
{
    public class RedisDatabaseRepository : IRedisDatabaseRepository
    {
        public IDatabase Database { get { return connection.GetDatabase(); } }

        private readonly ConnectionMultiplexer connection;

        public RedisDatabaseRepository(IOptions<RedisConfiguration> redisConfig, ILogger<RedisDatabaseRepository> logger)
        {
            try
            {
                connection = redisConfig.Value.Redis;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ConnectToRedisDatabase, ex, "Failed to connect to Redis Database!");
            }
        }
    }
}
