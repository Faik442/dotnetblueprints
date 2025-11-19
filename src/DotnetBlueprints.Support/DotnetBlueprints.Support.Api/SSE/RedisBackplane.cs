using DotnetBlueprints.SharedKernel.Domain.Events;
using StackExchange.Redis;
using System.Text.Json;

namespace DotnetBlueprints.Support.Api.SSE;

public sealed class RedisBackplane : IHostedService
{
    private readonly IConnectionMultiplexer _mux;
    private readonly ISseDispatcher _dispatcher;
    private const string ChannelName = "support:tickets";
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public RedisBackplane(IConnectionMultiplexer mux, ISseDispatcher dispatcher)
    {
        _mux = mux;
        _dispatcher = dispatcher;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var sub = _mux.GetSubscriber();
        await sub.SubscribeAsync(ChannelName, async (_, msg) =>
        {
            try
            {
                var evt = JsonSerializer.Deserialize<TicketChangedIntegrationEvent>(msg, JsonOpts);
                if (evt is not null)
                    await _dispatcher.PublishAsync(evt, CancellationToken.None);
            }
            catch { /* swallow & log */ }
        });
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public static async Task PublishAsync(IConnectionMultiplexer mux, TicketChangedIntegrationEvent evt, CancellationToken ct = default)
    {
        var sub = mux.GetSubscriber();
        var payload = JsonSerializer.Serialize(evt, JsonOpts);
        _ = await sub.PublishAsync(ChannelName, payload);
    }
}
