using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ClosedXML.Excel;
using Microsoft.Data.Sqlite;

namespace Digital.Services
{
    public class ImportService
    {
        private readonly DatabaseService _dbService;

        public ImportService(DatabaseService dbService)
        {
            _dbService = dbService;
        }

        // Импорт радиаторов из файла (два листа: LaggarTT и Meteor)
        public string ImportRadiators(string filePath)
        {
            var log = new List<string>();
            int totalImported = 0;
            try
            {
                using var workbook = new XLWorkbook(filePath);
                
                // Лист 1: LaggarTT
                var laggarSheet = workbook.Worksheet("LaggarTT");
                log.Add("Обработка листа LaggarTT...");
                Console.WriteLine("Обработка листа LaggarTT...");
                int laggarCount = ImportRadiatorsFromSheet(laggarSheet, "LaggarTT", log);
                totalImported += laggarCount;

                // Лист 2: Meteor
                var meteorSheet = workbook.Worksheet("Meteor");
                log.Add("Обработка листа Meteor...");
                Console.WriteLine("Обработка листа Meteor...");
                int meteorCount = ImportRadiatorsFromSheet(meteorSheet, "Meteor", log);
                totalImported += meteorCount;

                log.Add($"Импорт завершен. Всего товаров: {totalImported}");
                Console.WriteLine($"Импорт завершен. Всего товаров: {totalImported}");
            }
            catch (Exception ex)
            {
                log.Add($"ОШИБКА: {ex.Message}");
                Console.WriteLine($"ОШИБКА: {ex.Message}");
            }
            return string.Join("\n", log);
        }

        private int ImportRadiatorsFromSheet(IXLWorksheet sheet, string brand, List<string> log)
        {
            int rowCount = 0;
            for (int row = 2; row <= sheet.LastRowUsed().RowNumber(); row++)
            {
                var identifier = sheet.Cell(row, 1).GetValue<string>(); // K 10/300/400
                if (string.IsNullOrWhiteSpace(identifier)) continue;

                var options = sheet.Cell(row, 2).GetValue<string>()?.Trim(); // K, VK
                var layer = sheet.Cell(row, 3).GetValue<string>()?.Trim(); // 10, 11, 20...
                var article = sheet.Cell(row, 9).GetValue<string>(); // Артикул
                if (string.IsNullOrWhiteSpace(article)) continue;

                var name = sheet.Cell(row, 8).GetValue<string>(); // Наименование
                var height = double.TryParse(sheet.Cell(row, 4).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var h) ? h : 0;
                var length = double.TryParse(sheet.Cell(row, 5).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var l) ? l : 0;
                var depth = double.TryParse(sheet.Cell(row, 6).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var d) ? d : 0;
                var weightNet = double.TryParse(sheet.Cell(row, 10).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var wn) ? wn : 0;
                var weightGross = double.TryParse(sheet.Cell(row, 11).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var wg) ? wg : 0;
                var heatOutputKw = double.TryParse(sheet.Cell(row, 12).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var hk) ? hk : 0;
                var heatOutputW = double.TryParse(sheet.Cell(row, 13).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var hw) ? hw : 0;
                var coefficientN = double.TryParse(sheet.Cell(row, 14).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var cn) ? cn : 0;
                var heatOutputF = double.TryParse(sheet.Cell(row, 15).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var hf) ? hf : 0;
                var capacityPerM = double.TryParse(sheet.Cell(row, 16).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var cp) ? cp : 0;
                var volumeL = double.TryParse(sheet.Cell(row, 17).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var vl) ? vl : 0;
                var gtin = sheet.Cell(row, 18).GetValue<string>();

                var connStr = _dbService.GetConnectionString();
                using var conn = new SqliteConnection(connStr);
                conn.Open();

                // Проверяем, есть ли артикул
                using var checkCmd = conn.CreateCommand();
                checkCmd.CommandText = "SELECT COUNT(*) FROM Products WHERE Article = @Article";
                checkCmd.Parameters.AddWithValue("@Article", article);
                var exists = (long)checkCmd.ExecuteScalar() > 0;

                using var cmd = conn.CreateCommand();
                if (exists)
                {
                    cmd.CommandText = @"UPDATE Products 
                        SET Name = @Name, SpecData = @SpecData, RRP = @RRP, Status = 'Активен'
                        WHERE Article = @Article";
                }
                else
                {
                    cmd.CommandText = @"INSERT INTO Products (Id, Article, Type, Name, BrandId, SpecData, RRP, Status) 
                        VALUES (@Id, @Article, 'Radiator', @Name, @BrandId, @SpecData, @RRP, 'Активен')";
                }

                cmd.Parameters.AddWithValue("@Id", Guid.NewGuid().ToString());
                cmd.Parameters.AddWithValue("@Article", article);
                cmd.Parameters.AddWithValue("@Name", name ?? "");
                cmd.Parameters.AddWithValue("@BrandId", brand == "LaggarTT" ? 1 : 2);
                cmd.Parameters.AddWithValue("@SpecData", System.Text.Json.JsonSerializer.Serialize(new {
                    Height = height, Length = length, Depth = depth,
                    WeightNet = weightNet, WeightGross = weightGross,
                    HeatOutputKw = heatOutputKw, HeatOutputW = heatOutputW,
                    CoefficientN = coefficientN, HeatOutputF = heatOutputF,
                    CapacityPerM = capacityPerM, VolumeL = volumeL, GTIN = gtin ?? "",
                    Options = options ?? "",
                    Layer = layer ?? ""
                }));
                cmd.Parameters.AddWithValue("@RRP", 0.0); // Пока 0, цену можно задать вручную

                cmd.ExecuteNonQuery();
                rowCount++;
            }
            log.Add($"  Обработано радиаторов: {rowCount}");
            Console.WriteLine($"  Обработано радиаторов: {rowCount}");
            return rowCount;
        }

        // Импорт котлов из файла характеристик
        public string ImportBoilers(string filePath)
        {
            var log = new List<string>();
            int totalImported = 0;
            try
            {
                using var workbook = new XLWorkbook(filePath);
                var sheet = workbook.Worksheet(1); // Первый лист
                
                log.Add("Обработка котлов...");
                Console.WriteLine("Обработка котлов...");
                totalImported = ImportBoilersFromSheet(sheet, log);
                
                log.Add($"Импорт завершен. Всего котлов: {totalImported}");
                Console.WriteLine($"Импорт завершен. Всего котлов: {totalImported}");
            }
            catch (Exception ex)
            {
                log.Add($"ОШИБКА: {ex.Message}");
                Console.WriteLine($"ОШИБКА: {ex.Message}");
            }
            return string.Join("\n", log);
        }

        private int ImportBoilersFromSheet(IXLWorksheet sheet, List<string> log)
        {
            int rowCount = 0;
            string? currentGroup = null; // Сохраняем название группы
            
            for (int row = 2; row <= sheet.LastRowUsed().RowNumber(); row++)
            {
                var name = sheet.Cell(row, 1).GetValue<string>()?.Trim();
                
                // Сохраняем название группы
                if (!string.IsNullOrWhiteSpace(name))
                {
                    currentGroup = name;
                }
                
                // Если название пустое, используем название группы
                if (string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(currentGroup))
                {
                    name = currentGroup;
                }

                // Пропускаем строки без артикула
                var article = sheet.Cell(row, 3).GetValue<string>()?.Trim();
                if (string.IsNullOrWhiteSpace(article)) continue;

                var voltage = sheet.Cell(row, 2).GetValue<string>();
                var brandCountry = sheet.Cell(row, 4).GetValue<string>();
                var boilerType = sheet.Cell(row, 5).GetValue<string>();
                var power = double.TryParse(sheet.Cell(row, 6).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var p) ? p : 0;
                var area = double.TryParse(sheet.Cell(row, 7).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var a) ? a : 0;
                var installation = sheet.Cell(row, 8).GetValue<string>();
                var circuits = sheet.Cell(row, 9).GetValue<string>();
                var height = double.TryParse(sheet.Cell(row, 10).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var h) ? h : 0;
                var width = double.TryParse(sheet.Cell(row, 11).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var w) ? w : 0;
                var depth = double.TryParse(sheet.Cell(row, 12).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var d) ? d : 0;
                var weight = double.TryParse(sheet.Cell(row, 13).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var wt) ? wt : 0;
                var efficiency = double.TryParse(sheet.Cell(row, 14).GetValue<string>()?.Replace(",", "."), CultureInfo.InvariantCulture, out var e) ? e : 0;
                var combustionChamber = sheet.Cell(row, 15).GetValue<string>();
                var heatExchanger = sheet.Cell(row, 16).GetValue<string>();
                var flueType = sheet.Cell(row, 17).GetValue<string>();
                var flueDiameter = sheet.Cell(row, 18).GetValue<string>();
                var gasDiameter = sheet.Cell(row, 19).GetValue<string>();
                var heatingDiameter = sheet.Cell(row, 20).GetValue<string>();
                var maxGasConsumption = sheet.Cell(row, 21).GetValue<string>();
                var photo1 = sheet.Cell(row, 22).GetValue<string>();
                var photo2 = sheet.Cell(row, 23).GetValue<string>();
                var photo3 = sheet.Cell(row, 24).GetValue<string>();
                var photo4 = sheet.Cell(row, 25).GetValue<string>();
                var photo5 = sheet.Cell(row, 26).GetValue<string>();
                var photo6 = sheet.Cell(row, 27).GetValue<string>();
                var photo7 = sheet.Cell(row, 28).GetValue<string>();
                var description = sheet.Cell(row, 30).GetValue<string>();

                // Определяем бренд по названию
                var brandId = name.Contains("LaggarTT", StringComparison.OrdinalIgnoreCase) ? 1 : 2;
                var type = "Boiler";

                var connStr = _dbService.GetConnectionString();
                using var conn = new SqliteConnection(connStr);
                conn.Open();

                // Проверяем, есть ли артикул
                using var checkCmd = conn.CreateCommand();
                checkCmd.CommandText = "SELECT COUNT(*) FROM Products WHERE Article = @Article";
                checkCmd.Parameters.AddWithValue("@Article", article);
                var exists = (long)checkCmd.ExecuteScalar() > 0;

                using var cmd = conn.CreateCommand();
                if (exists)
                {
                    cmd.CommandText = @"UPDATE Products 
                        SET Name = @Name, SpecData = @SpecData, RRP = @RRP, Status = 'Активен'
                        WHERE Article = @Article";
                }
                else
                {
                    cmd.CommandText = @"INSERT INTO Products (Id, Article, Type, Name, BrandId, SpecData, RRP, Status) 
                        VALUES (@Id, @Article, @Type, @Name, @BrandId, @SpecData, @RRP, 'Активен')";
                }

                cmd.Parameters.AddWithValue("@Id", Guid.NewGuid().ToString());
                cmd.Parameters.AddWithValue("@Article", article);
                cmd.Parameters.AddWithValue("@Type", type);
                cmd.Parameters.AddWithValue("@Name", name);
                cmd.Parameters.AddWithValue("@BrandId", brandId);
                cmd.Parameters.AddWithValue("@SpecData", System.Text.Json.JsonSerializer.Serialize(new {
                    Voltage = voltage ?? "",
                    BrandCountry = brandCountry ?? "",
                    BoilerType = boilerType ?? "",
                    PowerKw = power,
                    AreaM2 = area,
                    Installation = installation ?? "",
                    Circuits = circuits ?? "",
                    Height = height,
                    Width = width,
                    Depth = depth,
                    Weight = weight,
                    Efficiency = efficiency,
                    CombustionChamber = combustionChamber ?? "",
                    HeatExchanger = heatExchanger ?? "",
                    FlueType = flueType ?? "",
                    FlueDiameter = flueDiameter ?? "",
                    GasDiameter = gasDiameter ?? "",
                    HeatingDiameter = heatingDiameter ?? "",
                    MaxGasConsumption = maxGasConsumption ?? "",
                    Photos = new[] { photo1, photo2, photo3, photo4, photo5, photo6, photo7 }.Where(p => !string.IsNullOrWhiteSpace(p)).ToArray(),
                    Description = description ?? ""
                }));
                cmd.Parameters.AddWithValue("@RRP", 0.0);

                cmd.ExecuteNonQuery();
                rowCount++;
                
                // Лог для первых 3 строк
                if (row <= 4)
                {
                    Console.WriteLine($"  Row {row}: name=\"{name}\", article=\"{article}\"");
                }
            }
            return rowCount;
        }
    }
}