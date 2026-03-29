using System;

namespace CrashQuantLab.AI.Chat;

public enum ChatRole
{
    System,
    User,
    Assistant
}

public sealed class ChatMessage
{
    public ChatRole Role { get; init; }
    public string Content { get; init; } = "";
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
}

