using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.WebUtilities;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();

var recommendationBaseUrl = builder.Configuration["RecommendationService:BaseUrl"]
    ?? throw new InvalidOperationException("Set RecommendationService:BaseUrl in configuration.");
builder.Services.AddHttpClient("RecommendationService", client =>
    client.BaseAddress = new Uri(recommendationBaseUrl, UriKind.Absolute));

var transientFailures = new PredicateBuilder<RecommendationResponse>()
    .Handle<HttpRequestException>()
    .HandleResult(response => response.StatusCode == StatusCodes.Status503ServiceUnavailable);

var pipelines = new Dictionary<ResilienceMode, ResiliencePipeline<RecommendationResponse>>
{
    [ResilienceMode.Baseline] = ResiliencePipeline<RecommendationResponse>.Empty,
    [ResilienceMode.Timeout] = new ResiliencePipelineBuilder<RecommendationResponse>()
        .AddTimeout(TimeSpan.FromSeconds(1))
        .Build(),
    [ResilienceMode.Retry] = new ResiliencePipelineBuilder<RecommendationResponse>()
        .AddRetry(new RetryStrategyOptions<RecommendationResponse>
        {
            ShouldHandle = transientFailures,
            MaxRetryAttempts = 2,
            Delay = TimeSpan.FromMilliseconds(250)
        })
        .Build(),
    [ResilienceMode.CircuitBreaker] = new ResiliencePipelineBuilder<RecommendationResponse>()
        .AddCircuitBreaker(new CircuitBreakerStrategyOptions<RecommendationResponse>
        {
            ShouldHandle = transientFailures,
            MinimumThroughput = 2,
            FailureRatio = 1,
            SamplingDuration = TimeSpan.FromSeconds(20),
            BreakDuration = TimeSpan.FromSeconds(30)
        })
        .Build()
};

var app = builder.Build();

app.MapOpenApi();
app.UseSwaggerUI(options =>
    options.SwaggerEndpoint("../openapi/v1.json", "CheckoutService"));

app.MapGet("/health", () => Results.Ok(new { service = "CheckoutService", status = "ok" }));

app.MapGet("/checkout", async (
    int? delayMs, bool? fail, ResilienceMode? mode, HttpContext context,
    IHttpClientFactory clients, CancellationToken cancellationToken) =>
{
    var route = QueryHelpers.AddQueryString("recommendations", new Dictionary<string, string?>
    {
        ["delayMs"] = delayMs?.ToString(CultureInfo.InvariantCulture),
        ["fail"] = fail?.ToString()
    });

    if (!pipelines.TryGetValue(mode ?? ResilienceMode.Baseline, out var pipeline))
    {
        return Results.BadRequest(new { error = "Unknown resilience mode." });
    }

    var attempts = 0;
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Recommendation-Attempts"] =
            attempts.ToString(CultureInfo.InvariantCulture);
        return Task.CompletedTask;
    });

    try
    {
        using var client = clients.CreateClient("RecommendationService");
        var result = await pipeline.ExecuteAsync(async token =>
        {
            attempts++;
            using var response = await client.GetAsync(route, token);
            return new RecommendationResponse(
                (int)response.StatusCode,
                response.Content.Headers.ContentType?.ToString(),
                await response.Content.ReadAsStringAsync(token));
        }, cancellationToken);

        return Results.Content(result.Body, result.ContentType, statusCode: result.StatusCode);
    }
    catch (TimeoutRejectedException)
    {
        return Results.Problem(
            title: "RecommendationService exceeded Checkout's timeout",
            statusCode: StatusCodes.Status504GatewayTimeout);
    }
    catch (BrokenCircuitException)
    {
        return Results.Problem(
            title: "Checkout circuit breaker is open",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch (HttpRequestException)
    {
        return Results.Problem(
            title: "Checkout could not reach RecommendationService",
            statusCode: StatusCodes.Status502BadGateway);
    }
})
    .WithSummary("Call RecommendationService and return its response")
    .Produces<RecommendationsResponse>()
    .Produces(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status502BadGateway)
    .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
    .ProducesProblem(StatusCodes.Status504GatewayTimeout);

app.Run();

record RecommendationsResponse(string[] Recommendations);


record RecommendationResponse(int StatusCode, string? ContentType, string Body);

[JsonConverter(typeof(JsonStringEnumConverter<ResilienceMode>))]
enum ResilienceMode
{
    Baseline,
    Timeout,
    Retry,
    CircuitBreaker
}
