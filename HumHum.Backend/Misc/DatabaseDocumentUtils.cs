using HumHum.Backend.Attributes;
using HumHum.Backend.Interfaces;
using System.Reflection;

namespace HumHum.Backend.Misc
{
    public static class DatabaseDocumentUtils
    {
        public static string GetCollectionName<TDocument>() where TDocument : IDocument
        {
            return typeof(TDocument).GetCustomAttribute<CollectionAttribute>().Name;
        }
    }
}
