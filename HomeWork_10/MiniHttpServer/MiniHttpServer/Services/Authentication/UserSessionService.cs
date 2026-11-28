using System.Collections.Concurrent;
using MiniHttpServer.Framework.Authentication;

namespace MiniHttpServer.Services.Authentication;

public sealed class UserSessionService(TimeProvider? timeProvider = null) : IUserSessionService
{
    private readonly ConcurrentDictionary<string, SessionInfo> _sessions = new();
    private readonly TimeProvider _clock = timeProvider ?? TimeProvider.System;
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(30);

    public string CreateSession(int userId)
    {
        string id = Guid.NewGuid().ToString("N");
        if (!_sessions.TryAdd(id, new SessionInfo(userId, _clock.GetUtcNow().Add(SessionLifetime))))
            throw new InvalidOperationException("Не удалось создать уникальный сеанс.");
        return id;
    }

    public int? GetUserId(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId) || !_sessions.TryGetValue(sessionId, out var session))
            return null;
        if (session.ExpiresAt <= _clock.GetUtcNow())
        {
            _sessions.TryRemove(sessionId, out _);
            return null;
        }
        return session.UserId;
    }

    public void RemoveSession(string? sessionId)
    {
        if (!string.IsNullOrWhiteSpace(sessionId)) _sessions.TryRemove(sessionId, out _);
    }

    private sealed record SessionInfo(int UserId, DateTimeOffset ExpiresAt);
}
