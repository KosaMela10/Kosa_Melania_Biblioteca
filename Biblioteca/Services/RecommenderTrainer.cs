using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using Microsoft.ML.Trainers;

namespace Biblioteca.Services;

public class RecommenderTrainer(BibliotecaContext db, IWebHostEnvironment env)
{
    public async Task<(double Rmse, int Count)> TrainAsync()
    {
        var ratings = await db.Rating.AsNoTracking()
            .Select(r => new BookRating
            {
                UserId = r.ReaderId,
                BookId = r.BookID,
                Label = r.Stars
            })
            .ToListAsync();

        var ml = new MLContext(seed: 42);
        var dataView = ml.Data.LoadFromEnumerable(ratings);
        var split = ml.Data.TrainTestSplit(dataView, testFraction: 0.2);

        var options = new MatrixFactorizationTrainer.Options
        {
            MatrixColumnIndexColumnName = "UserIdEncoded",
            MatrixRowIndexColumnName = "BookIdEncoded",
            LabelColumnName = nameof(BookRating.Label),
            NumberOfIterations = 20,
            ApproximationRank = 100
        };

        var pipeline = ml.Transforms.Conversion.MapValueToKey(outputColumnName: "UserIdEncoded", inputColumnName: nameof(BookRating.UserId))
            .Append(ml.Transforms.Conversion.MapValueToKey(outputColumnName: "BookIdEncoded", inputColumnName: nameof(BookRating.BookId)))
            .Append(ml.Recommendation().Trainers.MatrixFactorization(options));

        var model = pipeline.Fit(split.TrainSet);
        var predictions = model.Transform(split.TestSet);
        var metrics = ml.Regression.Evaluate(predictions, labelColumnName: nameof(BookRating.Label));

        var dir = Path.Combine(env.ContentRootPath, "MLModels");
        Directory.CreateDirectory(dir);
        var modelPath = Path.Combine(dir, "BookRecommender.zip");
        ml.Model.Save(model, dataView.Schema, modelPath);

        return (metrics.RootMeanSquaredError, ratings.Count);
    }
}