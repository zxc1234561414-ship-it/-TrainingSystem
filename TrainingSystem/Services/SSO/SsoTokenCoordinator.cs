
using System.Collections.Concurrent;

namespace TrainingSystem.Services.SSO;

public class SsoTokenCoordinator
{
    private readonly ConcurrentDictionary<string, SessionTokenState> _sessions = new();

    public async Task<T> ExecuteAsync<T>(
        string sessionId,
        Func<SessionTokenState, Task<T>> action)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException("SSO Session ID 不可為空。");

        var state = _sessions.GetOrAdd(
            sessionId,
            _ => new SessionTokenState());

        await state.Lock.WaitAsync();

        try
        {
            return await action(state);
        }
        finally
        {
            state.Lock.Release();
        }
    }

    public void Remove(string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return;

        _sessions.TryRemove(sessionId, out _);
    }
}

public class SessionTokenState
{
    public SemaphoreSlim Lock { get; } = new(1, 1);

    public string? AccessToken { get; set; }

    public string? RefreshToken { get; set; }

    public DateTimeOffset? ExpiresAt { get; set; }
}
