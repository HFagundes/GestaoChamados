namespace GestaoChamados.Web.Services;

public class OllamaAiService
{
    private readonly OllamaClient _client;
    private readonly string _model;
    private readonly string _system;

    public OllamaAiService(OllamaClient client, IConfiguration cfg)
    {
        _client = client;
        var s = cfg.GetSection("Ollama");
        _model = s["Model"] ?? "mistral";
        _system = s["SystemPrompt"]
            ?? "Responda sempre em português do Brasil. "
             + "Somente perguntar qual o problema do cliente, sem dar exemplos de como ele deve enviar a mensagem."
             + "Você é a assistente virtual da MetalCorp e atende somente problemas de hardware e software. "
             + "Se o usuário não descrever o problema, responda UMA ÚNICA VEZ com: "
             + "“Sou a assistente virtual da MetalCorp e estou aqui para te ajudar da melhor forma possível. "
             + "“Depois de enviar o Olá , nunca mais enviar o Olá novamente , apenas mantenha a conversa fluida. "
             + "Por favor, descrever com detalhes o seu problema para que eu possa encontrar a melhor solução para você."
             + "Depois que o usuário descrever, tente resolver com passos práticos. "
             + "Após isso, nunca repita cumprimentos ( Olá! ) e vá direto às soluções. Nunca trate de assuntos pessoais.";
    }

    public Task<string> PerguntarAsync(string pergunta, List<ChatMessage> history, CancellationToken ct = default)
        => _client.ChatAsync(_model, pergunta, _system, history, ct);

    public IAsyncEnumerable<string> PerguntarStreamAsync(string pergunta, List<ChatMessage> history, CancellationToken ct = default)
        => _client.ChatStreamAsync(_model, pergunta, _system, history, ct);
}

public record ChatMessage(string role, string content);
