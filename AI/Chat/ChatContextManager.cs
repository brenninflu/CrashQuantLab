using System;
using System.Collections.Generic;
using System.Linq;

namespace CrashQuantLab.AI.Chat;

public sealed class ChatContextManager
{
    private readonly List<ChatMessage> _messages = new();

    public int MaxMessages { get; set; } = 24;

    public IReadOnlyList<ChatMessage> Messages => _messages;

    public void Add(ChatRole role, string content)
    {
        _messages.Add(new ChatMessage
        {
            Role = role,
            Content = content ?? "",
            TimestampUtc = DateTime.UtcNow
        });

        if (_messages.Count > MaxMessages)
            _messages.RemoveRange(0, _messages.Count - MaxMessages);
    }

    public IReadOnlyList<ChatMessage> GetRecent(int max)
    {
        if (max <= 0) return Array.Empty<ChatMessage>();
        return _messages.TakeLast(Math.Min(max, _messages.Count)).ToList();
    }

    public void Clear() => _messages.Clear();
}

