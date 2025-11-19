using DotnetBlueprints.SharedKernel.Domain.Events;
using DotnetBlueprints.Support.Api.SSE;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using StackExchange.Redis;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddSingleton<SseConnections>();
builder.Services.AddSingleton<ISseDispatcher, TicketSseDispatcher>();
builder.Services.AddHostedService<RedisBackplane>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")!));

builder.Services.AddResponseCompression();
builder.Services.AddCors(o => o.AddPolicy("sse", p => p
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()
    .WithExposedHeaders("Content-Type")
    .SetIsOriginAllowed(_ => true)));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseResponseCompression();
app.UseHttpsRedirection();
app.UseCors("sse");
app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.Use(async (ctx, next) =>
    {
        // Eğer kimlik yoksa "fake agent" ata
        if (!(ctx.User?.Identity?.IsAuthenticated ?? false))
        {
            // Testte kullanacağın sabit agentId (Guid "N" formatında)
            var testAgentId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
            var claims = new[] { new Claim("sub", testAgentId) };
            var identity = new ClaimsIdentity(claims, "DevAuth");
            ctx.User = new ClaimsPrincipal(identity);
        }
        await next();
    });
}

app.UseAuthorization();

app.MapPost("/api/support/test/publish", async (
    IConnectionMultiplexer mux,
    [FromBody] TicketChangedIntegrationEvent evt) =>
{
    await RedisBackplane.PublishAsync(mux, evt);
    return Results.Ok();
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/api/support/sse", async (HttpContext ctx, SseConnections conns) =>
{
    // Kim bu? → agentId
    // Tercih: userId claim'i "sub" veya özel claim. Guid "N" formatta tutalım.
    var userId = ctx.User.FindFirst("sub")?.Value;
    if (string.IsNullOrWhiteSpace(userId))
        return Results.Unauthorized();

    ctx.Response.Headers.CacheControl = "no-cache";
    ctx.Response.Headers.Connection = "keep-alive";
    ctx.Response.Headers["X-Accel-Buffering"] = "no"; // Nginx
    ctx.Response.ContentType = "text/event-stream; charset=utf-8";

    // tarayıcı reconnnect interval
    await ctx.Response.WriteAsync("retry: 10000\n\n");

    // register
    var client = conns.Register(userId, ctx.Response, ctx.RequestAborted);

    // heartbeat
    var heartbeat = Task.Run(async () =>
    {
        while (!ctx.RequestAborted.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(15), ctx.RequestAborted).ContinueWith(_ => { });
            if (!ctx.RequestAborted.IsCancellationRequested)
                await ctx.Response.WriteAsync($": ping {DateTimeOffset.UtcNow:O}\n\n");
            await ctx.Response.Body.FlushAsync();
        }
    }, ctx.RequestAborted);

    // event loop
    try
    {
        await foreach (var frame in client.Reader.ReadAllAsync(ctx.RequestAborted))
        {
            await ctx.Response.WriteAsync(frame, ctx.RequestAborted);
            await ctx.Response.Body.FlushAsync(ctx.RequestAborted);
        }
    }
    catch (OperationCanceledException) { /* client disconnected */ }

    return Results.Empty;
});

app.Run();
