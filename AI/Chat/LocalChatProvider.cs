using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CrashQuantLab.AI.Chat;

public sealed class LocalChatProvider : IChatProvider
{
    public LocalChatProvider(Func<string, string> respond)
    {
        _ = respond;
    }

    public Task<string> GetReplyAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        string user = (request.UserMessage ?? "").Trim();
        string lower = user.ToLowerInvariant();
        var s = request.Snapshot;
        string lastAssistant = request.Context.Reverse().FirstOrDefault(m => m.Role == ChatRole.Assistant)?.Content ?? "";

        if (string.IsNullOrWhiteSpace(user))
            return Task.FromResult("Me diga o que você quer fazer no app.");

        if (IsGreeting(lower))
            return Task.FromResult("Oi! Como posso te ajudar hoje?");

        if (lower is "boa noite" or "boa tarde" or "bom dia")
            return Task.FromResult(user + "! Como posso ajudar?");

        if (lower.Contains("status") || lower.Contains("como está") || lower.Contains("como ta") || lower.Contains("como tá"))
        {
            string crashes = s.CrashHistoryTail.Count > 0
                ? string.Join(", ", s.CrashHistoryTail.TakeLast(5).Select(v => v.ToString("F2") + "x"))
                : "sem dados ainda";

            return Task.FromResult(
                $"Agora: {(s.RoundInProgress ? "rodada ativa" : "rodada parada")} | mult {s.CurrentMultiplier:F2}x | último crash {s.LastCrashDetected:F2}x.\n" +
                $"Crashes recentes: {crashes}");
        }

        if (lower.Contains("config") && (lower.Contains("llm") || lower.Contains("openai") || lower.Contains("api")))
        {
            return Task.FromResult(
                "Para ativar um LLM, edite o config.json e preencha LlmBaseUrl, LlmApiKey e LlmModel. Se estiver vazio, o chat usa o modo local.");
        }

        if (lower.Contains("crash") || lower.Contains("multiplicador") || lower.Contains("multiplier"))
        {
            string tail = s.CrashHistoryTail.Count > 0
                ? string.Join(", ", s.CrashHistoryTail.TakeLast(8).Select(v => v.ToString("F2") + "x"))
                : "sem dados ainda";

            return Task.FromResult(
                $"Entendi. No momento estou vendo mult {s.CurrentMultiplier:F2}x e {(s.RoundInProgress ? "rodada ativa" : "rodada parada")}.\n" +
                $"Crashes recentes: {tail}\n" +
                "Me diga o que está acontecendo (não registra / fantasma / trava) que eu te ajudo a ajustar.");
        }

        string fallback =
            "Entendi. Quer que eu responda como conversa normal ou você quer uma análise técnica do sistema?";
        if (string.Equals(lastAssistant.Trim(), fallback, StringComparison.Ordinal))
            fallback = "Certo. Quer seguir no papo normal ou prefere que eu entre no modo técnico e te guie por diagnósticos?";
        return Task.FromResult(fallback);
    }

    private static bool IsGreeting(string lower)
    {
        return lower is "oi" or "ola" or "olá" or "eai" or "e aí" or "hey" or "hi" or "hello";
    }
}
