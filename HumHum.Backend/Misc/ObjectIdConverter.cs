using MongoDB.Bson;
using Newtonsoft.Json;
using System;

namespace HumHum.Backend.Misc
{
    public class ObjectIdConverter : JsonConverter<ObjectId>
    {
        public override ObjectId ReadJson(JsonReader reader, Type objectType, ObjectId existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            string data = (string)reader.Value;
            ObjectId id = new ObjectId(data);

/*            if (id == ObjectId.Empty)
            {
                throw new JsonSerializationException("Failed to deserialize Object Id");
            }*/

            return id;
        }

        public override void WriteJson(JsonWriter writer, ObjectId value, JsonSerializer serializer)
        {
            serializer.Serialize(writer, value.ToString());
        }
    }
}
