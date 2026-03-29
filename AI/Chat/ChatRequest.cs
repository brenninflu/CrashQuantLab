using System.Collections.Generic;

namespace CrashQuantLab.AI.Chat;

public sealed class ChatRequest
{
    public string UserMessage { get; init; } = "";
    public IReadOnlyList<ChatMessage> Context { get; init; } = new List<ChatMessage>();
    public ProgramStateSnapshot Snapshot { get; init; } = new ProgramStateSnapshot();
    public bool IncludeGameFrame { get; init; }
}

