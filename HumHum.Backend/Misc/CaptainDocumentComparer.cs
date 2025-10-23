using HumHum.Backend.DataModels;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace HumHum.Backend.Misc
{
    public class CaptainDocumentComparer : IEqualityComparer<CaptainDocument>
    {
        public bool Equals(CaptainDocument x, CaptainDocument y)
        {
            return x?.CategoryId == y?.CategoryId;
        }

        public int GetHashCode([DisallowNull] CaptainDocument obj)
        {
            return obj.CategoryId.GetHashCode();
        }
    }
}
