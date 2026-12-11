using System.Net;
using System.Text;
using System.Text.Json;

namespace Anam.Tests;

/// <summary>Provides a closed-network fixture for testing LLM provider response parsing.</summary>
internal sealed class FakeChatHandler : HttpMessageHandler
{
    private readonly string _modelReply;
    public string? LastPayload { get; private set; }
    public string? LastAuthorization { get; private set; }

    public FakeChatHandler(string modelReply) => _modelReply = modelReply;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Post) throw new InvalidOperationException("Expected a chat POST.");
        LastPayload = await request.Content!.ReadAsStringAsync(cancellationToken);
        LastAuthorization = request.Headers.Authorization?.ToString();
        var json = JsonSerializer.Serialize(new { choices = new[] { new { message = new { content = _modelReply } } } });
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }
}
