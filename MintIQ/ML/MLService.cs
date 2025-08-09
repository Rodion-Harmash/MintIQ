using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms;
using MintIQ.DTOs;
using MintIQ.Data;
using Microsoft.EntityFrameworkCore;

namespace MintIQ.ML
{
    public class MLService
    {
        private readonly MintIQDbContext _context;
        private readonly string _pythonPath = "python";
        private readonly string _forecastOutputDir = "forecast_output";
        private readonly string _imageOutputDir = "image_output";

        public MLService(MintIQDbContext context)
        {
            _context = context;
        }

        public (string quality, decimal? estimatedPrice) EvaluateImage(string imagePath)
        {
            var outputPath = Path.Combine(_imageOutputDir, Path.GetFileNameWithoutExtension(imagePath) + ".json");
            Directory.CreateDirectory(_imageOutputDir);

            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = _pythonPath,
                    Arguments = $"ML/predict_quality.py --image \"{imagePath}\" --output \"{outputPath}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardErrorEncoding = Encoding.UTF8,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();
            string stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode != 0 || !File.Exists(outputPath))
            {
                Console.WriteLine("Помилка при виконанні predict_quality.py: " + stderr);
                return ("невизначено", null);
            }

            var jsonContent = File.ReadAllText(outputPath);
            var json = JsonDocument.Parse(jsonContent).RootElement;

            var quality = json.GetProperty("quality").GetString();
            return (quality, null);
        }

        public async Task<string> GetForecastTextSummaryAsync(int coinId)
        {
            var (forecast, score) = await GetForecastWithScoreAsync(coinId);

            if (forecast == null || forecast.Count == 0)
                return "Прогноз недоступний або не згенерований.";

            var sb = new StringBuilder();
            if (score.HasValue)
                sb.AppendLine($"Точність моделі (R²): {score.Value:0.0000}\n");

            foreach (var entry in forecast)
            {
                sb.AppendLine($"→ Через {entry.Key} днів: Δ = {entry.Value.Delta:0.00} грн ({entry.Value.Percent:0.00}%) → {entry.Value.Description}");
            }

            return sb.ToString();
        }

        public async Task<float> PredictPriceTrendAsync(int coinId)
        {
            var forecast = await GetForecastWithScoreAsync(coinId);
            if (forecast.Forecasts.TryGetValue(7, out var dto))
                return dto.Delta;
            return 0f;
        }

        public async Task<Dictionary<int, TrendForecastDTO>> GetMultiHorizonTrendAsync(int coinId)
        {
            var (forecast, _) = await GetForecastWithScoreAsync(coinId);
            return forecast;
        }

        public async Task<Dictionary<int, float>> GetForecastValuesAsync(int coinId)
        {
            var (forecast, _) = await GetForecastWithScoreAsync(coinId);
            var values = new Dictionary<int, float>();
            foreach (var kv in forecast)
                values[kv.Key] = kv.Value.Delta;
            return values;
        }

        public async Task<(Dictionary<int, TrendForecastDTO> Forecasts, float? Score)> GetForecastWithScoreAsync(int coinId)
        {
            string outputPath = Path.Combine(_forecastOutputDir, $"{coinId}.json");

            if (!File.Exists(outputPath))
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = _pythonPath,
                        Arguments = $"ML/predict_price_trend.py {coinId}",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        StandardErrorEncoding = Encoding.UTF8,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                string stderr = await process.StandardError.ReadToEndAsync();
                process.WaitForExit();

                if (process.ExitCode != 0)
                {
                    Console.WriteLine($"Помилка при запуску Python-скрипта: {stderr}");
                    return (new(), null);
                }

                if (!File.Exists(outputPath))
                {
                    Console.WriteLine($"Файл з прогнозом не знайдено: {outputPath}");
                    return (new(), null);
                }
            }

            var jsonContent = await File.ReadAllTextAsync(outputPath);
            var json = JsonDocument.Parse(jsonContent).RootElement;

            var forecasts = new Dictionary<int, TrendForecastDTO>();
            float? score = null;

            if (json.TryGetProperty("score", out var scoreElem) && scoreElem.ValueKind == JsonValueKind.Number)
                score = scoreElem.GetSingle();

            if (json.TryGetProperty("horizons", out var horizons))
            {
                foreach (var item in horizons.EnumerateObject())
                {
                    if (!int.TryParse(item.Name, out int days))
                        continue;

                    var obj = item.Value;
                    float delta = obj.GetProperty("delta").GetSingle();
                    float percent = obj.GetProperty("percent").GetSingle();

                    forecasts[days] = new TrendForecastDTO
                    {
                        Delta = delta,
                        Percent = percent,
                        Description = percent switch
                        {
                            > 5 => "Ймовірне зростання",
                            < -5 => "Ймовірне падіння",
                            _ => "Стабільна динаміка"
                        }
                    };
                }
            }

            return (forecasts, score);
        }
    }
}
