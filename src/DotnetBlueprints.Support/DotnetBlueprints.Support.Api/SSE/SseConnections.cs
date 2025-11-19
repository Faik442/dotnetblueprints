using DotnetBlueprints.SharedKernel.Domain.Events;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;

namespace DotnetBlueprints.Support.Api.SSE;

public interface ISseDispatcher
{
    Task PublishAsync(TicketChangedIntegrationEvent evt, CancellationToken ct = default);
}

public sealed class SseConnections
{
    // userId -> (connectionId -> client)
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, SseClient>> _byUser =
        new(StringComparer.Ordinal);

    public SseClient Register(string userId, HttpResponse response, CancellationToken ct)
    {
        var connId = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<string>(new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });
        var client = new SseClient(connId, userId, response, channel, ct);

        var bucket = _byUser.GetOrAdd(userId, _ => new());
        bucket[connId] = client;

        ct.Register(() =>
        {
            if (_byUser.TryGetValue(userId, out var bag))
            {
                bag.TryRemove(connId, out _);
                if (bag.Count == 0) _byUser.TryRemove(userId, out _);
            }
            client.Writer.TryComplete();
        });

        return client;
    }

    public ValueTask BroadcastToUserAsync(string userId, string sseFrame)
    {
        if (_byUser.TryGetValue(userId, out var bag))
        {
            foreach (var kv in bag.Values)
                kv.Writer.TryWrite(sseFrame);
        }
        return ValueTask.CompletedTask;
    }

    public async ValueTask BroadcastToUsersAsync(IEnumerable<string> userIds, string sseFrame)
    {
        foreach (var uid in userIds)
            await BroadcastToUserAsync(uid, sseFrame);
    }
}

public sealed class SseClient
{
    public Guid ConnectionId { get; }
    public string UserId { get; }
    public HttpResponse Response { get; }
    public Channel<string> Channel { get; }
    public ChannelWriter<string> Writer => Channel.Writer;
    public ChannelReader<string> Reader => Channel.Reader;
    public CancellationToken CancellationToken { get; }

    public SseClient(Guid connectionId, string userId, HttpResponse response, Channel<string> channel, CancellationToken ct)
    {
        ConnectionId = connectionId;
        UserId = userId;
        Response = response;
        Channel = channel;
        CancellationToken = ct;
    }
}

public sealed class TicketSseDispatcher : ISseDispatcher
{
    private readonly SseConnections _connections;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public TicketSseDispatcher(SseConnections connections) => _connections = connections;

    public async Task PublishAsync(TicketChangedIntegrationEvent evt, CancellationToken ct = default)
    {
        // Hedef kullanıcı(lar)ı belirle:
        var targets = ResolveTargets(evt); // örn. sadece AssigneeId, ya da takım/izleyici listesi.
        if (!targets.Any()) return;

        // SSE frame formatı:
        // id: <EventId>\nevent: <EventType>\ndata: <json>\n\n
        var json = JsonSerializer.Serialize(evt, JsonOpts);
        var frame = $"id: {evt.EventId}\nevent: {evt.EventType}\ndata: {json}\n\n";
        await _connections.BroadcastToUsersAsync(targets, frame);
    }

    // Basit örnek (yalnızca atanan kullanıcı):
    private static IEnumerable<string> ResolveTargets(TicketChangedIntegrationEvent evt)
    {
        if (evt.AssigneeId.HasValue)
            return new[] { evt.AssigneeId.Value.ToString("N") }; // UserId claim ile aynı formatta tut
        return Array.Empty<string>();
    }
}
