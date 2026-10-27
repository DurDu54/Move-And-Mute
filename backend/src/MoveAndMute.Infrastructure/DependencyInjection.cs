using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MoveAndMute.Infrastructure.Persistence;
using MoveAndMute.Application.Rooms;
using MoveAndMute.Application.Puzzle;

namespace MoveAndMute.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("MoveAndMute");

        services.AddDbContext<MoveAndMuteDbContext>(options => options.UseNpgsql(
            string.IsNullOrWhiteSpace(connectionString)
                ? "Host=localhost;Database=moveandmute;Username=moveandmute;Password=moveandmute"
                : connectionString));

        services.AddScoped<IRoomStore, EfRoomStore>();
        services.AddScoped<IGuestSessionStore, EfGuestSessionStore>();
        services.AddScoped<IRoomChatStore, EfRoomChatStore>();
        services.AddScoped<IPuzzleStore, EfPuzzleStore>();

        return services;
    }
}
