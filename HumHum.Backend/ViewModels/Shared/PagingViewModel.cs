using System.Collections.Generic;
using X.PagedList;

namespace HumHum.Backend.ViewModels.Shared
{
    public class PagingViewModel<T>
    {
        public IReadOnlyList<T> Items { get; set; }


        public StaticPagedList<T> PagedItems;

        public int Count { get; set; }
    }
}
