using DotnetBlueprints.Support.Api.SSE;
using StackExchange.Redis;

namespace DotnetBlueprints.Support.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddSupportPresentation(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers();
        // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
        services.AddOpenApi();

        services.AddSingleton<SseConnections>();
        services.AddSingleton<ISseDispatcher, TicketSseDispatcher>();
        services.AddHostedService<RedisBackplane>();

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();

        services.AddSingleton<IConnectionMultiplexer>(_ =>
            ConnectionMultiplexer.Connect(configuration.GetConnectionString("Redis")!));

        services.AddResponseCompression();
        services.AddCors(o => o.AddPolicy("sse", p => p
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .WithExposedHeaders("Content-Type")
            .SetIsOriginAllowed(_ => true)));

        return services;
    }
}
