using System.Text.Json;
using System.Text.Json.Serialization;
using System.Net.Http.Json;

namespace GestaoChamados.Web.Services;

public class OllamaClient
{
    private readonly HttpClient _http;
    public OllamaClient(HttpClient http) => _http = http;

    private static object BuildRequest(string model, string systemMessage, string userMessage, IEnumerable<ChatMessage> history, bool stream)
    {
        // Constrói: system + histórico (assistant/user) + mensagem atual do user
        var msgs = new List<object> { new { role = "system", content = systemMessage } };
        if (history != null)
        {
            foreach (var m in history)
                msgs.Add(new { role = m.role, content = m.content });
        }
        msgs.Add(new { role = "user", content = userMessage });

        return new { model, messages = msgs, stream };
    }

    public async Task<string> ChatAsync(string model, string userMessage, string systemMessage, IEnumerable<ChatMessage> history, CancellationToken ct = default)
    {
        var req = BuildRequest(model, systemMessage, userMessage, history, stream: false);
        using var resp = await _http.PostAsJsonAsync("/api/chat", req, ct);
        resp.EnsureSuccessStatusCode();

        var json = await resp.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
        return json.GetProperty("message").GetProperty("content").GetString() ?? "";
    }

    public async IAsyncEnumerable<string> ChatStreamAsync(string model, string userMessage, string systemMessage, IEnumerable<ChatMessage> history, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var req = BuildRequest(model, systemMessage, userMessage, history, stream: true);

        using var httpReq = new HttpRequestMessage(HttpMethod.Post, "/api/chat")
        { Content = JsonContent.Create(req) };

        using var resp = await _http.SendAsync(httpReq, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();

        using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream && !ct.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(line)) continue;

            string? delta = null;
            try
            {
                var obj = JsonSerializer.Deserialize<OllamaStreamChunk>(line);
                if (obj?.Message?.Content is string content && content.Length > 0)
                    delta = content;
            }
            catch { /* ignora linhas inválidas */ }

            if (!string.IsNullOrEmpty(delta))
                yield return delta;
        }
    }

    private sealed class OllamaStreamChunk
    {
        [JsonPropertyName("message")] public OllamaMsg? Message { get; set; }
    }
    private sealed class OllamaMsg
    {
        [JsonPropertyName("role")] public string? Role { get; set; }
        [JsonPropertyName("content")] public string? Content { get; set; }
    }
}
