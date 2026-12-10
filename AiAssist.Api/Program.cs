using System.Threading.RateLimiting;
using AiAssist.Api.Configuration;
using AiAssist.Api.Middleware;
using AiAssist.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Prompts are capped at 2000 chars; anything near this size is abuse, not a prompt.
builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = AssistLimits.MaxRequestBodyBytes);

builder.Services.Configure<AzureOpenAiOptions>(builder.Configuration.GetSection(AzureOpenAiOptions.SectionName));
builder.Services.AddHttpClient<AzureOpenAiClient>();
builder.Services.AddScoped<AssistService>();
builder.Services.AddScoped<IAiClient>(sp =>
{
    var options = sp.GetRequiredService<IConfiguration>().GetSection(AzureOpenAiOptions.SectionName).Get<AzureOpenAiOptions>();
    var hasAzureConfig =
        !string.IsNullOrWhiteSpace(options?.Endpoint) &&
        !string.IsNullOrWhiteSpace(options?.ApiKey) &&
        !string.IsNullOrWhiteSpace(options?.DeploymentName);

    return hasAzureConfig ? sp.GetRequiredService<AzureOpenAiClient>() : new MockAiClient();
});

builder.Services.AddRateLimiter(options =>
{
    // Partitioned per client IP so one noisy caller cannot exhaust the budget for everyone.
    options.AddPolicy("assist", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 5
            }));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddControllers();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseApiSecurityHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseMiddleware<RequestBodyLimitMiddleware>();
app.UseHttpsRedirection();
app.UseRateLimiter();
app.MapControllers();
// Portfolio-wide probe convention is /health + /ready; the /health/* paths stay for existing callers.
app.MapHealthChecks("/health");
app.MapHealthChecks("/ready");
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

app.Run();

public partial class Program;
