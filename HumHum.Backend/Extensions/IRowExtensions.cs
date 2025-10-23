using NPOI.SS.UserModel;

namespace HumHum.Backend.Extensions
{
    public static class IRowExtensions
    {
        public static void CreateCell(this IRow row, int index, CellType cellType, string value, ICellStyle style)
        {
            ICell cell = row.CreateCell(index, cellType);

            cell.SetCellType(cellType);
            cell.SetCellValue(value);

            cell.CellStyle = style;
        }

        public static void CreateCell(this IRow row, int index, CellType cellType, int value, ICellStyle style)
        {
            ICell cell = row.CreateCell(index, cellType);

            cell.SetCellType(cellType);
            cell.SetCellValue(value);

            cell.CellStyle = style;
        }

        public static void CreateCell(this IRow row, int index, CellType cellType, double value, ICellStyle style)
        {
            ICell cell = row.CreateCell(index, cellType);

            cell.SetCellType(cellType);
            cell.SetCellValue(value);

            cell.CellStyle = style;
        }

        public static void CreateFormulaCell(this IRow row, int index, string cellFormula, ICellStyle style)
        {
            ICell cell = row.CreateCell(index, CellType.Formula);

            cell.SetCellType(CellType.Formula);
            cell.SetCellFormula(cellFormula);

            cell.CellStyle = style;
        }
    }
}
