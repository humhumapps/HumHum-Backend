using System.Collections.Generic;

namespace HumHum.Backend.ApiModels
{
    public record PaginationModel<T>(int CurrentPage, int PageSize, long TotalCount, IEnumerable<T> Data);
}
