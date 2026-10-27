using MoveAndMute.Api.Hubs;
using MoveAndMute.Api.Rooms;
using MoveAndMute.Application.Rooms;
using MoveAndMute.Infrastructure;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using MoveAndMute.Domain.Rooms;
using MoveAndMute.Domain.Puzzle;
using System.Text.Json.Serialization;
using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using MoveAndMute.Api.Traffic;
using MoveAndMute.Api.Logging;

var builder = WebApplication.CreateBuilder(args);

var dataLogQueue = new DataLogQueue();
builder.Services.AddSingleton(dataLogQueue);
builder.Services.AddHostedService<DataLogWriterService>();
builder.Services.AddHostedService<DataLogRetentionWorker>();
builder.Logging.AddProvider(new DatabaseLogProvider(dataLogQueue));

builder.Services.AddSignalR().AddJsonProtocol(options =>
    options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (allowedOrigins.Length > 0)
{
    builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
}
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<RoomConnectionTracker>();
builder.Services.AddSingleton<PuzzleDragCoordinator>();
builder.Services.AddScoped<RoomApplicationService>();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<RoomLifecycleWorker>();
builder.Services.AddHostedService<PuzzleImageRetentionWorker>();
builder.Services.AddHostedService<TrafficAccessLogRetentionWorker>();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownProxies.Clear();
    options.KnownProxies.Add(IPAddress.Loopback);
    options.KnownProxies.Add(IPAddress.IPv6Loopback);
    // Nginx runs on the VDS and reaches this container through Docker's published
    // loopback port; Docker's bridge gateway is therefore also a trusted peer.
    options.KnownProxies.Add(IPAddress.Parse("172.30.0.1"));
});

var app = builder.Build();

// Nginx is bound to loopback and only forwards the client address after validating
// Cloudflare's CF-Connecting-IP against Cloudflare's published proxy ranges.
app.UseForwardedHeaders();

// API responses contain room state and guest-scoped data. Ask browsers and
// intermediary proxies (including Cloudflare) not to cache them.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/hubs"))
    {
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["Cache-Control"] = "private, no-store";
            context.Response.Headers["Pragma"] = "no-cache";
            return Task.CompletedTask;
        });
    }

    await next();
});

app.UseExceptionHandler(handler => handler.Run(async context =>
{
    var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    context.RequestServices.GetRequiredService<ILoggerFactory>()
        .CreateLogger("ApiErrors").LogError(exception, "Request failed with request ID {RequestId}", context.TraceIdentifier);
    var (status, title) = exception switch
    {
        RoomRuleViolationException => (StatusCodes.Status400BadRequest, "Oda kuralı sağlanmadı."),
        PuzzleRuleViolationException => (StatusCodes.Status400BadRequest, "Puzzle hamlesi geçersiz."),
        KeyNotFoundException => (StatusCodes.Status404NotFound, "Oda bulunamadı."),
        DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Oda aynı anda değişti. Son durumu yenileyip tekrar deneyin."),
        _ => (StatusCodes.Status500InternalServerError, "Beklenmeyen bir sunucu hatası oluştu.")
    };
    context.Response.StatusCode = status;
    await Results.Problem(title: title, statusCode: status).ExecuteAsync(context);
}));
app.UseMiddleware<TrafficAccessLogMiddleware>();
if (allowedOrigins.Length > 0) app.UseCors();

app.MapGet("/health/live", () => Results.Ok(new { status = "ok" }));
app.MapRoomEndpoints();
app.MapRoomImageEndpoints();
app.MapHub<PuzzleRoomHub>("/hubs/puzzle-room");

app.Run();
