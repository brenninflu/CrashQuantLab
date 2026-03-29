using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace CrashQuantLab.AI.Chat;

public sealed class ChatEngine
{
    private readonly ChatContextManager _context = new();
    private readonly IChatProvider _provider;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public ChatEngine(IChatProvider provider)
    {
        _provider = provider;
    }

    public static ChatEngine Create(string? baseUrl, string? apiKey, string? model, Func<string, string> localRespond)
    {
        if (!string.IsNullOrWhiteSpace(baseUrl) && !string.IsNullOrWhiteSpace(apiKey) && !string.IsNullOrWhiteSpace(model))
        {
            var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            return new ChatEngine(new OpenAiCompatibleChatProvider(http, baseUrl!, apiKey!, model!));
        }

        return new ChatEngine(new LocalChatProvider(localRespond));
    }

    public async Task<string> RespondAsync(string userMessage, ProgramStateSnapshot snapshot, bool includeGameFrame, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _context.Add(ChatRole.User, userMessage);

            var req = new ChatRequest
            {
                UserMessage = userMessage,
                Context = _context.GetRecent(18),
                Snapshot = snapshot,
                IncludeGameFrame = includeGameFrame
            };

            string reply = await _provider.GetReplyAsync(req, cancellationToken).ConfigureAwait(false);
            _context.Add(ChatRole.Assistant, reply);
            return reply;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void ClearContext() => _context.Clear();
}

