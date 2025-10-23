using StackExchange.Redis;

namespace HumHum.Backend.Models
{
    public class RedisConfiguration
    {
        public ConnectionMultiplexer Redis { get; set; }
    }
}
