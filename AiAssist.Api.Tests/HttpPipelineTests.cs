using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AiAssist.Api.Tests;

public sealed class HttpPipelineTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public HttpPipelineTests(WebApplicationFactory<Program> factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Assist_InMockMode_ReturnsOk_With_CorrelationId()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/assist")
        {
            Content = JsonContent.Create(new { prompt = "help me design retries" })
        };
        request.Headers.Add("X-Correlation-ID", "assist-1");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("assist-1", response.Headers.GetValues("X-Correlation-ID").Single());
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task Oversized_Body_IsRejected_With_413()
    {
        var huge = new string('a', 20 * 1024);
        using var content = new StringContent($"{{\"prompt\":\"{huge}\"}}", Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/assist", content);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Prompt_Over_MaxLength_IsRejected_With_ValidationProblem()
    {
        var response = await _client.PostAsJsonAsync("/api/assist", new { prompt = new string('a', 2001) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/ready")]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Health_Endpoints_Return_Ok(string path)
    {
        var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
