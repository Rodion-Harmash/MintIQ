using System;
using System.Diagnostics;
using System.IO;

namespace MintIQ.Parsers
{
    public class ParserScheduler
    {
        public void RunAllParsers()
        {
            Console.WriteLine("🔄 Запуск парсерів...");

            try
            {
                RunUaCoinsParser();
                RunAuctionLotsParser();
                Console.WriteLine("✅ Усі потрібні парсери успішно завершили роботу.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Помилка запуску парсерів: {ex.Message}");
            }
        }

        private void RunUaCoinsParser()
        {
            Console.WriteLine("▶ Запуск UaCoinsParser...");
            var parserPath = Path.Combine(AppContext.BaseDirectory, "Parsers", "UaCoinsParser.py");

            if (!File.Exists(parserPath))
            {
                Console.WriteLine($"⚠ Файл {parserPath} не знайдено.");
                return;
            }

            ExecutePythonScript(parserPath);
        }

        private void RunAuctionLotsParser()
        {
            Console.WriteLine("▶ Запуск AuctionLotsParser...");
            var parserPath = Path.Combine(AppContext.BaseDirectory, "Parsers", "AuctionLotsParser.py");

            if (!File.Exists(parserPath))
            {
                Console.WriteLine($"⚠ Файл {parserPath} не знайдено.");
                return;
            }

            ExecutePythonScript(parserPath);
        }

        private void ExecutePythonScript(string scriptPath)
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "python",
                    Arguments = $"\"{scriptPath}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (!string.IsNullOrEmpty(output))
                Console.WriteLine(output);

            if (!string.IsNullOrEmpty(error))
                Console.WriteLine($"⚠ Помилки:\n{error}");
        }
    }
}
