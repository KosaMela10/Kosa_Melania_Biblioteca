using BibliotecaGrpc;
using Grpc.Core;
using Grpc.Net.Client;

const string serverAddress = "https://localhost:7139";

using var channel = GrpcChannel.ForAddress(serverAddress);
var client = new Recommender.RecommenderClient(channel);

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== Biblioteca gRPC Client ===");
    Console.WriteLine("1. Recommend (unary)");
    Console.WriteLine("2. StreamRecommendations (server streaming)");
    Console.WriteLine("3. RateBooks (client streaming)");
    Console.WriteLine("4. Cold start / top=0 teszt (Recommend)");
    Console.WriteLine("5. RateBooks több értékeléssel (pl. érvénytelen csillag teszt)");
    Console.WriteLine("0. Kilépés");
    Console.Write("Választás: ");

    var choice = Console.ReadLine()?.Trim();
    if (choice == "0") break;

    try
    {
        switch (choice)
        {
            case "1":
                await RunRecommendAsync(client);
                break;

            case "2":
                await RunStreamRecommendationsAsync(client);
                break;

            case "3":
                await RunRateBooksAsync(client);
                break;

            case "4":
                await RunColdStartTestAsync(client);
                break;

            case "5":
                await RunRateBooksBatchAsync(client);
                break;

            default:
                Console.WriteLine("Érvénytelen választás.");
                break;
        }
    }
    catch (RpcException ex)
    {
        Console.WriteLine($"gRPC hiba ({ex.StatusCode}): {ex.Status.Detail}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Hiba történt: {ex.Message}");
    }
}

static async Task RunRecommendAsync(Recommender.RecommenderClient client)
{
    Console.Write("Reader ID: ");
    var readerId = ReadIntOrDefault(1);
    Console.Write("Top (pl. 5): ");
    var top = ReadIntOrDefault(5);

    var reply = await client.RecommendAsync(new RecommendRequest
    {
        ReaderId = readerId,
        Top = top
    });

    Console.WriteLine($"Találatok ({reply.Books.Count} db):");
    foreach (var b in reply.Books)
    {
        Console.WriteLine($" - [{b.BookId}] {b.Title} | Score: {b.Score:F3} | Fallback: {b.Fallback}");
    }
}

static async Task RunStreamRecommendationsAsync(Recommender.RecommenderClient client)
{
    Console.Write("Reader ID: ");
    var readerId = ReadIntOrDefault(1);
    Console.Write("Top (pl. 5): ");
    var top = ReadIntOrDefault(5);

    using var call = client.StreamRecommendations(new RecommendRequest
    {
        ReaderId = readerId,
        Top = top
    });

    Console.WriteLine("Streamelt ajánlások:");
    int count = 0;
    await foreach (var b in call.ResponseStream.ReadAllAsync())
    {
        count++;
        Console.WriteLine($" {count}. [{b.BookId}] {b.Title} | Score: {b.Score:F3} | Fallback: {b.Fallback}");
    }
}

static async Task RunRateBooksAsync(Recommender.RecommenderClient client)
{
    Console.Write("Reader ID: ");
    var readerId = ReadIntOrDefault(1);
    Console.Write("Book ID: ");
    var bookId = ReadIntOrDefault(1);
    Console.Write("Stars (1-5): ");
    var stars = ReadIntOrDefault(5);

    using var call = client.RateBooks();

    await call.RequestStream.WriteAsync(new RatingInput
    {
        ReaderId = readerId,
        BookId = bookId,
        Stars = stars
    });

    await call.RequestStream.CompleteAsync();
    var summary = await call.ResponseAsync;

    Console.WriteLine($"Összegzés -> Saved: {summary.Saved}, Rejected: {summary.Rejected}, Average: {summary.Average:F2}");
}

static async Task RunColdStartTestAsync(Recommender.RecommenderClient client)
{
    Console.Write("Reader ID (pl. 999 vagy új olvasó): ");
    var readerId = ReadIntOrDefault(999);
    Console.Write("Top (0 = alapértelmezett 5): ");
    var top = ReadIntOrDefault(0);

    var reply = await client.RecommendAsync(new RecommendRequest
    {
        ReaderId = readerId,
        Top = top
    });

    Console.WriteLine($"Válasz ({reply.Books.Count} db):");
    foreach (var b in reply.Books)
    {
        Console.WriteLine($" - [{b.BookId}] {b.Title} | Score: {b.Score:F3} | Fallback: {b.Fallback}");
    }
}

static async Task RunRateBooksBatchAsync(Recommender.RecommenderClient client)
{
    Console.Write("Reader ID: ");
    var readerId = ReadIntOrDefault(1);
    Console.Write("Hány értékelést küldesz? (pl. 2): ");
    var count = Math.Clamp(ReadIntOrDefault(2), 1, 10);

    using var call = client.RateBooks();

    for (int i = 1; i <= count; i++)
    {
        Console.WriteLine($"--- {i}. értékelés ---");
        Console.Write("Book ID: ");
        var bookId = ReadIntOrDefault(i);
        Console.Write("Stars (pl. 5 vagy érvénytelen 0/6): ");
        var stars = ReadIntOrDefault(5);

        await call.RequestStream.WriteAsync(new RatingInput
        {
            ReaderId = readerId,
            BookId = bookId,
            Stars = stars
        });
    }

    await call.RequestStream.CompleteAsync();
    var summary = await call.ResponseAsync;

    Console.WriteLine($"Összegzés -> Saved: {summary.Saved}, Rejected: {summary.Rejected}, Average: {summary.Average:F2}");
}

static int ReadIntOrDefault(int defaultValue)
{
    var input = Console.ReadLine();
    return int.TryParse(input, out var value) ? value : defaultValue;
}