using DotnetBlueprints.SharedKernel.Domain.Events;
using DotnetBlueprints.Support.Api;
using DotnetBlueprints.Support.Api.SSE;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using StackExchange.Redis;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddSupportPresentation(builder.Configuration);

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
        // If no identity, assign "fake agent"
        if (!(ctx.User?.Identity?.IsAuthenticated ?? false))
        {
            // Fixed agentId to use in test (Guid "N" format)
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
    // Who is this? -> agentId
    // Preference: userId claim "sub" or custom claim. Let's keep it in Guid "N" format.
    var userId = ctx.User.FindFirst("sub")?.Value;
    if (string.IsNullOrWhiteSpace(userId))
        return Results.Unauthorized();

    ctx.Response.Headers.CacheControl = "no-cache";
    ctx.Response.Headers.Connection = "keep-alive";
    ctx.Response.Headers["X-Accel-Buffering"] = "no"; // Nginx
    ctx.Response.ContentType = "text/event-stream; charset=utf-8";

    // browser reconnect interval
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
