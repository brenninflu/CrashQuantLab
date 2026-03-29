using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CrashQuantLab.AI.Chat;

public sealed class OpenAiCompatibleChatProvider : IChatProvider
{
    private readonly HttpClient _http;
    private readonly string _baseUrl;
    private readonly string _apiKey;
    private readonly string _model;

    public OpenAiCompatibleChatProvider(HttpClient http, string baseUrl, string apiKey, string model)
    {
        _http = http;
        _baseUrl = baseUrl.TrimEnd('/');
        _apiKey = apiKey;
        _model = model;
    }

    public async Task<string> GetReplyAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        var messages = BuildMessages(request);
        var payload = new Dictionary<string, object?>
        {
            ["model"] = _model,
            ["messages"] = messages,
            ["temperature"] = 0.3
        };

        string json = JsonSerializer.Serialize(payload);

        using var httpReq = new HttpRequestMessage(HttpMethod.Post, _baseUrl + "/v1/chat/completions");
        httpReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        httpReq.Content = new StringContent(json, Encoding.UTF8, "application/json");

        using var resp = await _http.SendAsync(httpReq, cancellationToken).ConfigureAwait(false);
        string body = await resp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
            return $"Falha no provedor LLM ({(int)resp.StatusCode}): {Truncate(body, 800)}";

        using var doc = JsonDocument.Parse(body);
        if (!doc.RootElement.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
            return "Resposta vazia do provedor LLM.";

        var msg = choices[0].GetProperty("message");
        if (!msg.TryGetProperty("content", out var content))
            return "Resposta inválida do provedor LLM.";

        return content.GetString() ?? "Resposta vazia do provedor LLM.";
    }

    private static List<Dictionary<string, object?>> BuildMessages(ChatRequest request)
    {
        var list = new List<Dictionary<string, object?>>();

        list.Add(new Dictionary<string, object?>
        {
            ["role"] = "system",
            ["content"] = BuildSystemPrompt()
        });

        list.Add(new Dictionary<string, object?>
        {
            ["role"] = "system",
            ["content"] = BuildSnapshotPrompt(request.Snapshot)
        });

        foreach (var m in request.Context)
        {
            string role = m.Role == ChatRole.User ? "user" :
                          m.Role == ChatRole.Assistant ? "assistant" : "system";
            list.Add(new Dictionary<string, object?>
            {
                ["role"] = role,
                ["content"] = m.Content
            });
        }

        if (request.IncludeGameFrame && !string.IsNullOrWhiteSpace(request.Snapshot.GameFramePngBase64))
        {
            list.Add(new Dictionary<string, object?>
            {
                ["role"] = "user",
                ["content"] = new object[]
                {
                    new Dictionary<string, object?>
                    {
                        ["type"] = "text",
                        ["text"] = request.UserMessage
                    },
                    new Dictionary<string, object?>
                    {
                        ["type"] = "image_url",
                        ["image_url"] = new Dictionary<string, object?>
                        {
                            ["url"] = "data:image/png;base64," + request.Snapshot.GameFramePngBase64
                        }
                    }
                }
            });
        }
        else
        {
            list.Add(new Dictionary<string, object?>
            {
                ["role"] = "user",
                ["content"] = request.UserMessage
            });
        }

        return list;
    }

    private static string BuildSystemPrompt()
    {
        return
            "Você é um assistente conversacional (estilo ChatGPT) embutido em um software WPF/C# de análise de jogo Crash. " +
            "O chat é apenas conversa com o usuário: seja natural, educado e objetivo. " +
            "Nunca inclua cálculos, probabilidades, logs internos ou raciocínio técnico no chat, a menos que o usuário peça explicitamente. " +
            "Use o snapshot do sistema apenas para dar contexto (estado atual, histórico), sem expor detalhes de implementação. " +
            "Se o usuário pedir análise técnica, responda de forma clara e sem despejar logs.";
    }

    private static string BuildSnapshotPrompt(ProgramStateSnapshot s)
    {
        var gameFrame = new
        {
            Included = s.GameFramePngBase64 != null,
            s.GameFrameWidth,
            s.GameFrameHeight
        };

        var obj = new
        {
            s.TimestampUtc,
            s.SettingsSummary,
            s.CurrentMultiplier,
            s.RoundInProgress,
            s.LastCrashDetected,
            CrashHistoryTail = s.CrashHistoryTail,
            MultiplierHistoryTail = s.MultiplierHistoryTail,
            s.HistoryOcrText,
            s.AudioTail,
            s.CrashTiming,
            GameFrame = gameFrame
        };
        return "SNAPSHOT_JSON:\n" + JsonSerializer.Serialize(obj);
    }

    private static string Truncate(string s, int max)
    {
        if (string.IsNullOrEmpty(s)) return "";
        if (s.Length <= max) return s;
        return s.Substring(0, max) + "...";
    }
}
