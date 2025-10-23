using Newtonsoft.Json;
using System.Threading.Tasks;

namespace HumHum.Backend.Misc
{
    public static class JsonConvertUtils
    {
        public static async Task<string> SerializeAsync(object data, JsonSerializerSettings serializerSettings = null)
        {
            return await Task.Run(() =>
            {
                return JsonConvert.SerializeObject(data, serializerSettings ?? Const.SerializerSettings);
            });
        }

        public static async Task<T> DeserializeAsync<T>(string data, JsonSerializerSettings serializerSettings = null)
        {
            return await Task.Run(() =>
            {
                return JsonConvert.DeserializeObject<T>(data, serializerSettings ?? Const.SerializerSettings);
            });
        }

        public static async Task<T> DeserializeOrDefaultAsync<T>(string data)
        {
            return await Task.Run(() =>
            {
                try
                {
                    return JsonConvert.DeserializeObject<T>(data, Const.SerializerSettings);
                }
                catch
                {

                }

                return default;
            });
        }
    }
}
