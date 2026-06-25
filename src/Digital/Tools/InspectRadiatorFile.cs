using ClosedXML.Excel;

var path = @"C:\Project\Digital\Doc\Копия Meteor LaggarTT аудитор от 06.04.2026_.xlsx";
using var wb = new XLWorkbook(path);

Console.WriteLine($"Листов: {wb.Worksheets.Count}");
foreach (var ws in wb.Worksheets)
{
    Console.WriteLine($"\n=== Лист: {ws.Name} ===");
    var lastRow = ws.LastRowUsed();
    var lastCol = ws.LastColumnUsed();
    Console.WriteLine($"Диапазон: A1:{lastCol.ColumnNumber()}x{lastRow.RowNumber()}");
    
    // Заголовки
    Console.WriteLine("\nЗаголовки:");
    for (int c = 1; c <= Math.Min(30, lastCol.ColumnNumber()); c++)
    {
        try
        {
            var cell = ws.Cell(1, c);
            var str = cell.GetValue<string>();
            if (!string.IsNullOrWhiteSpace(str))
                Console.WriteLine($"  [{c}] \"{str}\"");
        }
        catch { }
    }
    
    // Первые 5 строк данных
    Console.WriteLine("\nПервые строки:");
    for (int r = 2; r <= Math.Min(6, lastRow.RowNumber()); r++)
    {
        for (int c = 1; c <= Math.Min(30, lastCol.ColumnNumber()); c++)
        {
            try
            {
                var cell = ws.Cell(r, c);
                var str = cell.GetValue<string>();
                if (!string.IsNullOrWhiteSpace(str))
                    Console.WriteLine($"  [{r},{c}] \"{str}\"");
            }
            catch { }
        }
    }
}
