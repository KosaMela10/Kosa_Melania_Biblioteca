using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Controllers;

[ApiController]
[Route("api/eval-threshold")]
public class EvalController(DocumentIndex index, IWebHostEnvironment env) : ControllerBase
{
    public sealed record EvalItem(string Question, string? Source, string? Expected);

    public sealed record ThresholdMetric(
        string Config,
        double Threshold,
        int Tp,
        int Fp,
        int Fn,
        int Tn,
        double Precision,
        double Recall);

    [HttpGet]
    public async Task<ActionResult<List<ThresholdMetric>>> Get(CancellationToken ct)
    {
        var jsonPath = Path.Combine(env.ContentRootPath, "eval_regulament.json");
        if (!System.IO.File.Exists(jsonPath))
            return NotFound($"Nem található az eval_regulament.json itt: {jsonPath}");

        var jsonText = await System.IO.File.ReadAllTextAsync(jsonPath, ct);
        var items = JsonSerializer.Deserialize<List<EvalItem>>(jsonText,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];

        // Először lekérjük mind a 40 kérdésre a legjobb találati pontszámot ("regulament" forrásból)
        var scored = new List<(bool HasAnswer, double TopScore)>();
        foreach (var item in items)
        {
            bool hasAnswer = !string.Equals(item.Expected?.Trim(), "(fără răspuns)", StringComparison.OrdinalIgnoreCase);
            var hits = await index.SearchAsync(item.Question, 1, "regulament", ct);
            double topScore = hits.Count > 0 ? hits[0].Score : 0.0;
            scored.Add((hasAnswer, topScore));
        }

        (string Name, double Threshold)[] configs =
        [
            ("C1", 0.50),
            ("C2", 0.45),
            ("C3", 0.55)
        ];

        var results = new List<ThresholdMetric>();

        foreach (var (name, threshold) in configs)
        {
            int tp = 0, fp = 0, fn = 0, tn = 0;
            foreach (var (hasAnswer, topScore) in scored)
            {
                bool predictedYes = topScore >= threshold;
                if (predictedYes && hasAnswer) tp++;
                else if (predictedYes && !hasAnswer) fp++;
                else if (!predictedYes && hasAnswer) fn++;
                else tn++;
            }

            double precision = (tp + fp) == 0 ? 0.0 : (double)tp / (tp + fp);
            double recall = (tp + fn) == 0 ? 0.0 : (double)tp / (tp + fn);

            results.Add(new ThresholdMetric(
                name,
                threshold,
                tp,
                fp,
                fn,
                tn,
                Math.Round(precision, 4),
                Math.Round(recall, 4)));
        }

        Console.WriteLine("=== EVAL PRAG SCOR (40 intrebari) ===");
        foreach (var r in results)
        {
            Console.WriteLine($"{r.Config} (prag {r.Threshold:0.00}): Precision={r.Precision:0.0000}, Recall={r.Recall:0.0000} [TP={r.Tp}, FP={r.Fp}, FN={r.Fn}, TN={r.Tn}]");
        }

        return Ok(results);
    }
}