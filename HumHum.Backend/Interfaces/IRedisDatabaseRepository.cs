using StackExchange.Redis;

namespace HumHum.Backend.Interfaces
{
    public interface IRedisDatabaseRepository
    {
        IDatabase Database { get; }
    }
}
