using System.Collections.Generic;
using System.Text;
using MintIQ.DTOs;

namespace MintIQ.Utils
{
    public static class ForecastRenderer
    {
        public static string RenderTable(Dictionary<int, TrendForecastDTO> forecast)
        {
            if (forecast == null || forecast.Count == 0)
                return "<p style='color:#af4439;'>Дані прогнозу відсутні</p>";

            var sb = new StringBuilder();
            sb.AppendLine("<table style='margin: 0 auto; border-collapse: collapse;'>");
            sb.AppendLine("<thead><tr>" +
                          "<th style='border:1px solid #ccc; padding: 8px;'>Період</th>" +
                          "<th style='border:1px solid #ccc; padding: 8px;'>Ціна</th>" +
                          "<th style='border:1px solid #ccc; padding: 8px;'>Зміна</th>" +
                          "<th style='border:1px solid #ccc; padding: 8px;'>%</th>" +
                          "<th style='border:1px solid #ccc; padding: 8px;'>Тренд</th>" +
                          "</tr></thead><tbody>");

            foreach (var kvp in forecast)
            {
                int days = kvp.Key;
                var f = kvp.Value;

                string deltaSign = f.Delta >= 0 ? "+" : "";
                string color = f.Percent switch
                {
                    > 0.5f => "#2e7d32",
                    < -0.5f => "#c62828",
                    _ => "#555555"
                };


                sb.AppendLine($"<tr style='color:{color};'>" +
                    $"<td style='border:1px solid #ccc; padding: 6px;'>Через {days} днів</td>" +
                    $"<td style='border:1px solid #ccc; padding: 6px;'>{(f.Delta + f.Delta * f.Percent / 100):0.00} грн</td>" +
                    $"<td style='border:1px solid #ccc; padding: 6px;'>{deltaSign}{f.Delta:0.00}</td>" +
                    $"<td style='border:1px solid #ccc; padding: 6px;'>{deltaSign}{f.Percent:0.00}%</td>" +
                    $"<td style='border:1px solid #ccc; padding: 6px;'>{f.Description}</td>" +
                    $"</tr>");
            }

            sb.AppendLine("</tbody></table>");
            return sb.ToString();
        }


        public static string RenderSummary(Dictionary<int, TrendForecastDTO> forecast)
        {
            if (forecast == null || forecast.Count == 0)
                return "Немає прогнозів для відображення.";

            var sb = new StringBuilder();
            foreach (var kvp in forecast)
            {
                int days = kvp.Key;
                var f = kvp.Value;
                string sign = f.Delta >= 0 ? "+" : "";
                sb.AppendLine($"Через {days} днів: {sign}{f.Delta:0.00} грн ({sign}{f.Percent:0.00}%) – {f.Description}");
            }

            return sb.ToString().Replace("\n", "<br>");
        }
    }
}
