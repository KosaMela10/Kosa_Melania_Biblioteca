using Microsoft.ML.Data;

namespace Biblioteca.Models;

public class BookRating
{
    public float UserId { get; set; }
    public float BookId { get; set; }
    [ColumnName("Label")]
    public float Label { get; set; }
}

public class BookRatingPrediction
{
    public float Score { get; set; }
}

public class BookText
{
    public string Description { get; set; } = string.Empty;
}

public class GenrePrediction
{
    [ColumnName("PredictedLabel")]
    public string Genre { get; set; } = string.Empty;
    public float[] Score { get; set; } = [];
}