using DotnetBlueprints.SharedKernel.Domain.Events;
using DotnetBlueprints.Support.Api.SSE;
using MassTransit;
using StackExchange.Redis;

namespace DotnetBlueprints.Support.Api.Consumers;

public sealed class TicketChangedConsumer : IConsumer<TicketChangedIntegrationEvent>
{
    private readonly IConnectionMultiplexer _mux;
    public TicketChangedConsumer(IConnectionMultiplexer mux) => _mux = mux;

    public async Task Consume(ConsumeContext<TicketChangedIntegrationEvent> context)
    {
        await RedisBackplane.PublishAsync(_mux, context.Message, context.CancellationToken);
    }
}
