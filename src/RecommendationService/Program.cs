var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
var app = builder.Build();

app.MapOpenApi();
app.UseSwaggerUI(options =>
    options.SwaggerEndpoint("../openapi/v1.json", "RecommendationService"));

app.MapGet("/health", () => Results.Ok(new { service = "RecommendationService", status = "ok" }));

app.MapGet("/recommendations", async (int? delayMs, bool? fail, CancellationToken cancellationToken) =>
{
    var delay = delayMs.GetValueOrDefault();
    if (delay is < 0 or > 10_000)
    {
        return Results.BadRequest(new { error = "delayMs must be between 0 and 10000." });
    }

    if (delay > 0)
    {
        await Task.Delay(delay, cancellationToken);
    }

    if (fail == true)
    {
        return Results.Problem(
            title: "Simulated recommendation service failure",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    return Results.Ok(new RecommendationsResponse(["demo-product-1", "demo-product-2"]));
})
    .WithSummary("Get demo recommendations and optionally simulate latency or failure")
    .Produces<RecommendationsResponse>()
    .Produces(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

app.Run();

record RecommendationsResponse(string[] Recommendations);
