using System;
using System.IO;
using System.Linq;
using Microsoft.ML;
using MintIQ.Data;
using MintIQ.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML.Trainers;
using Microsoft.ML.Data;

namespace MintIQ.ML
{
    public class RecommenderModelBuilder
    {
        private readonly MLContext _mlContext;
        private readonly MintIQDbContext _dbContext;
        private const string ModelPath = "ML_Models/recommendation_model.zip";
        private const string TimestampPath = "ML_Models/last_trained_timestamp.txt";

        public RecommenderModelBuilder(MintIQDbContext dbContext)
        {
            _mlContext = new MLContext();
            _dbContext = dbContext;
        }

        public void TrainAndSaveModel()
        {
            Directory.CreateDirectory("ML_Models");

            var data = _dbContext.ViewHistories
                .Select(v => new RecommendationInput
                {
                    userId = (uint)v.UserProfileId,
                    coinId = (uint)v.CoinId,
                    Label = 1f
                }).ToList();

            if (data.Count < 5)
                throw new Exception("Недостатньо даних для тренування моделі.");

            var trainingData = _mlContext.Data.LoadFromEnumerable(data);

            var options = new MatrixFactorizationTrainer.Options
            {
                MatrixColumnIndexColumnName = nameof(RecommendationInput.userId),
                MatrixRowIndexColumnName = nameof(RecommendationInput.coinId),
                LabelColumnName = nameof(RecommendationInput.Label),
                NumberOfIterations = 6,
                ApproximationRank = 32
            };

            var estimator = _mlContext.Recommendation().Trainers.MatrixFactorization(options);
            var model = estimator.Fit(trainingData);

            _mlContext.Model.Save(model, trainingData.Schema, ModelPath);
            File.WriteAllText(TimestampPath, DateTime.UtcNow.ToString("o"));

            Console.WriteLine("Recommendation model trained and saved to: " + ModelPath);
        }

        public static DateTime? GetLastTrainedTime()
        {
            if (!File.Exists(TimestampPath))
                return null;

            return DateTime.TryParse(File.ReadAllText(TimestampPath), out var dt) ? dt : null;
        }
    }

    public class RecommendationInput
    {
        [KeyType(count: 100000)]
        public uint userId { get; set; }

        [KeyType(count: 1000000)]
        public uint coinId { get; set; }

        public float Label { get; set; }
    }

    public class RecommendationPrediction
    {
        public float Score { get; set; }
    }
}
