using System;
using System.IO;
using System.Threading.Tasks;
using MintIQ.DTOs;
using MintIQ.Models;
using MintIQ.ML;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace MintIQ.Services
{
    public class ImageEvaluationService
    {
        public MLService MlService { get; }

        public ImageEvaluationService(MLService mlService)
        {
            MlService = mlService;
        }

        public async Task<EvaluationResultDTO> EvaluateAsync(int userId, int coinId, string obversePath, string reversePath)
        {
            var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            Directory.CreateDirectory(uploadsDir);

            var combinedPath = Path.Combine(uploadsDir, "example.jpg");

            using (var obvImg = Image.Load<Rgb24>(obversePath))
            using (var revImg = Image.Load<Rgb24>(reversePath))
            {
                int width = obvImg.Width + revImg.Width;
                int height = Math.Max(obvImg.Height, revImg.Height);

                using (var combined = new Image<Rgb24>(width, height))
                {
                    combined.Mutate(ctx =>
                    {
                        ctx.DrawImage(obvImg, new Point(0, 0), 1);
                        ctx.DrawImage(revImg, new Point(obvImg.Width, 0), 1);
                        ctx.Resize(new Size(448, 224));
                    });

                    await combined.SaveAsJpegAsync(combinedPath);
                }
            }

            var result = MlService.EvaluateImage(combinedPath);
            string quality = result.quality;

            return new EvaluationResultDTO
            {
                CoinId = coinId,
                DetectedQuality = quality,
                EstimatedPrice = null,
                EvaluatedAt = DateTime.UtcNow
            };
        }
    }
}
