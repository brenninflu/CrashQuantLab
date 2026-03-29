using System.Threading;
using System.Threading.Tasks;

namespace CrashQuantLab.AI.Chat;

public interface IChatProvider
{
    Task<string> GetReplyAsync(ChatRequest request, CancellationToken cancellationToken);
}

