using Biblioteca.Data;
using Biblioteca.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.ML;

namespace Biblioteca.Services;

public record RecommendationResult(int BookId, string Title, float Score, bool Fallback = false);

public class RecommendationService
{
    private readonly BibliotecaContext _db;
    private readonly PredictionEnginePool<BookRating, BookRatingPrediction>? _pool;

    public RecommendationService(
        BibliotecaContext db,
        PredictionEnginePool<BookRating, BookRatingPrediction>? pool = null)
    {
        _db = db;
        _pool = pool;
    }

    public Task<List<RecommendationResult>> RecommendAsync(
        int readerId,
        int top = 5,
        CancellationToken ct = default)
        => GetRecommendationsAsync(readerId, top, ct);

    public async Task<List<RecommendationResult>> GetRecommendationsAsync(
        int readerId,
        int top = 5,
        CancellationToken ct = default)
    {
        var n = top <= 0 ? 5 : top;

        var bookRatings = _db.Set<BookRating>();
        var books = _db.Set<Book>();

        var rated = await bookRatings
            .AsNoTracking()
            .Where(r => r.UserId == readerId)
            .Select(r => r.BookId)
            .Distinct()
            .ToListAsync(ct);

        var candidates = await books
            .AsNoTracking()
            .Where(b => !rated.Contains(b.ID))
            .Select(b => new { b.ID, b.Title })
            .ToListAsync(ct);

        List<RecommendationResult> recs;

        if (_pool is not null)
        {
            recs = candidates
                .Select(b =>
                {
                    var prediction = _pool.Predict(
                        "BookRecommender",
                        new BookRating { UserId = readerId, BookId = b.ID });
                    return new RecommendationResult(b.ID, b.Title, prediction.Score, Fallback: false);
                })
                .Where(r => !float.IsNaN(r.Score))
                .OrderByDescending(r => r.Score)
                .Take(n)
                .ToList();
        }
        else
        {
            recs = new List<RecommendationResult>();
        }

        if (recs.Count > 0)
        {
            return recs;
        }

        // Cold start / fallback: ha nincs ML eredmény, a még nem értékelt (vagy összes) könyveket adja vissza
        var fallbackSource = candidates.Count > 0
            ? candidates
            : await books
                .AsNoTracking()
                .Select(b => new { b.ID, b.Title })
                .ToListAsync(ct);

        return fallbackSource
            .Take(n)
            .Select((b, index) => new RecommendationResult(
                b.ID,
                b.Title,
                Math.Max(1.0f, n - index),
                Fallback: true))
            .ToList();
    }
}