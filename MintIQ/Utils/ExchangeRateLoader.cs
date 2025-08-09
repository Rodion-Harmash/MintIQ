using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using MintIQ.DTOs;

namespace MintIQ.Utils
{
    public static class ExchangeRateLoader
    {
        public static List<ExchangeRateDto> LoadFromCsv(string relativePath)
        {
            var list = new List<ExchangeRateDto>();

            try
            {
                var path = Path.Combine(Directory.GetCurrentDirectory(), relativePath);
                if (!File.Exists(path))
                {
                    Console.WriteLine($"CSV-файл не знайдено: {path}");
                    return list;
                }

                using var reader = new StreamReader(path);
                string? line;
                bool isFirst = true;
                int count = 0;

                while ((line = reader.ReadLine()) != null)
                {
                    if (isFirst) { isFirst = false; continue; }

                    var parts = line.Split(';');
                    if (parts.Length < 3) continue;

                    if (DateTime.TryParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                        && decimal.TryParse(parts[1], NumberStyles.Any, CultureInfo.InvariantCulture, out var usd)
                        && decimal.TryParse(parts[2], NumberStyles.Any, CultureInfo.InvariantCulture, out var eur))
                    {
                        list.Add(new ExchangeRateDto
                        {
                            Date = date.ToString("yyyy-MM-dd"),
                            USD = usd,
                            EUR = eur
                        });
                        count++;
                    }
                }

                Console.WriteLine($"Завантажено курсів валют: {count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка читання CSV: {ex.Message}");
            }

            return list;
        }
    }
}
