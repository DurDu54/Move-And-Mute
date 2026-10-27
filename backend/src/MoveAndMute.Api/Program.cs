using MoveAndMute.Api.Hubs;
using MoveAndMute.Api.Rooms;
using MoveAndMute.Application.Rooms;
using MoveAndMute.Infrastructure;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using MoveAndMute.Domain.Rooms;
using MoveAndMute.Domain.Puzzle;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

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

var app = builder.Build();

app.UseExceptionHandler(handler => handler.Run(async context =>
{
    var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    context.RequestServices.GetRequiredService<ILoggerFactory>()
        .CreateLogger("ApiErrors").LogError(exception, "Request failed: {Path}", context.Request.Path);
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
if (allowedOrigins.Length > 0) app.UseCors();

app.MapGet("/health/live", () => Results.Ok(new { status = "ok" }));
app.MapRoomEndpoints();
app.MapHub<PuzzleRoomHub>("/hubs/puzzle-room");

app.Run();
