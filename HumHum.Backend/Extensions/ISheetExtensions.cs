using Microsoft.Extensions.Logging;
using NPOI.SS.UserModel;
using System;

namespace HumHum.Backend.Extensions
{
    public static class ISheetExtensions
    {
        public static void AutoSizeColumnSafely(this ISheet sheet, int column, ILogger logger)
        {
            try
            {
                sheet.AutoSizeColumn(column);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, $"Failed to autosize column with index: {column}");
            }
        }
    }
}
