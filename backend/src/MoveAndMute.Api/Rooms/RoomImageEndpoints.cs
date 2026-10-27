using MoveAndMute.Application.Rooms;
using MoveAndMute.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Buffers.Binary;

namespace MoveAndMute.Api.Rooms;

public static class RoomImageEndpoints
{
    private const int MaxImageBytes = 10 * 1024 * 1024;

    public static IEndpointRouteBuilder MapRoomImageEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var rooms = endpoints.MapGroup("/api/rooms");
        rooms.MapPost("/{code}/images", UploadAsync);
        rooms.MapGet("/{code}/images/{imageId}", GetAsync);
        return endpoints;
    }

    private static async Task<IResult> UploadAsync(
        string code,
        HttpRequest request,
        HttpContext context,
        IServiceScopeFactory scopeFactory,
        MoveAndMuteDbContext db,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        CancellationToken cancellationToken)
    {
        if (!IsSafeRoomCode(code)) return Results.NotFound();
        if (request.ContentLength is > MaxImageBytes) return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);

        var mediaType = request.ContentType?.Split(';', 2)[0].Trim().ToLowerInvariant();
        if (mediaType is not ("image/jpeg" or "image/png" or "image/webp")) return Results.BadRequest();

        await using var scope = scopeFactory.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<RoomApplicationService>();
        var token = context.Request.Cookies[RoomEndpoints.GuestCookieName];
        var guestId = await service.FindGuestSessionIdAsync(token, cancellationToken);
        if (guestId is null) return Results.Unauthorized();
        var roomId = await service.GetRoomIdForOwnerAsync(code, guestId.Value, cancellationToken);

        await using var buffer = new MemoryStream();
        var chunk = new byte[64 * 1024];
        int read;
        while ((read = await request.Body.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaxImageBytes) return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
            await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
        }

        var extension = DetectImageExtension(buffer.GetBuffer().AsSpan(0, checked((int)buffer.Length)));
        if (extension is null || !MatchesMediaType(extension, mediaType!)) return Results.BadRequest();

        var assetId = Guid.NewGuid();
        var imageId = FormatImageId(assetId, extension);
        var directory = RoomDirectory(configuration, environment, code);
        Directory.CreateDirectory(directory);
        var imageBytes = buffer.ToArray();
        var path = Path.Combine(directory, imageId + extension);
        db.PuzzleImageAssets.Add(new PuzzleImageAsset
        {
            Id = assetId,
            RoomId = roomId,
            GuestSessionId = guestId.Value,
            ContentType = mediaType!,
            SizeBytes = imageBytes.LongLength,
            Sha256 = Convert.ToHexString(SHA256.HashData(imageBytes)).ToLowerInvariant(),
            UploadedAtUtc = DateTimeOffset.UtcNow
        });
        try
        {
            await File.WriteAllBytesAsync(path, imageBytes, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            File.Delete(path);
            throw;
        }
        return Results.Ok(new { imagePreset = imageId });
    }

    private static async Task<IResult> GetAsync(
        string code,
        string imageId,
        MoveAndMuteDbContext db,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        CancellationToken cancellationToken)
    {
        if (!IsSafeRoomCode(code) || !TryParseImageId(imageId, out var assetId, out var extension)) return Results.NotFound();
        var asset = await db.PuzzleImageAssets.AsNoTracking()
            .Where(item => item.Id == assetId && item.Room.Code == code.ToUpperInvariant())
            .Select(item => item.ContentType)
            .SingleOrDefaultAsync(cancellationToken);
        if (asset is null || asset != ContentType(extension)) return Results.NotFound();
        var path = Path.Combine(RoomDirectory(configuration, environment, code), imageId + extension);
        return File.Exists(path)
            ? Results.File(path, asset, enableRangeProcessing: true)
            : Results.NotFound();
    }

    private static string RoomDirectory(IConfiguration configuration, IWebHostEnvironment environment, string code)
    {
        var root = configuration["PuzzleImages:StoragePath"];
        if (string.IsNullOrWhiteSpace(root)) root = Path.Combine(environment.ContentRootPath, "uploads", "puzzles");
        return Path.Combine(root, code.ToUpperInvariant());
    }

    private static bool IsSafeRoomCode(string code) =>
        code.Length is >= 4 and <= 12 && code.All(char.IsAsciiLetterOrDigit);

    private static string FormatImageId(Guid assetId, string extension) =>
        $"upload-{assetId:N}{extension switch { ".jpg" => "-jpg", ".png" => "-png", _ => "-webp" }}";

    private static bool TryParseImageId(string imageId, out Guid assetId, out string extension)
    {
        assetId = Guid.Empty;
        extension = string.Empty;
        if (!imageId.StartsWith("upload-", StringComparison.Ordinal) || imageId.Length is not (43 or 44)) return false;
        var guid = imageId.AsSpan("upload-".Length, 32);
        if (!Guid.TryParseExact(guid, "N", out assetId)) return false;
        extension = imageId.EndsWith("-jpg", StringComparison.Ordinal) ? ".jpg"
            : imageId.EndsWith("-png", StringComparison.Ordinal) ? ".png"
            : imageId.EndsWith("-webp", StringComparison.Ordinal) ? ".webp"
            : string.Empty;
        return extension.Length > 0;
    }

    private static string? DetectImageExtension(ReadOnlySpan<byte> data)
    {
        // Browser clients decode/re-encode the image before uploading. Also reject
        // incomplete containers here rather than persisting a header-only file.
        if (data.Length >= 4 && data[0] == 0xff && data[1] == 0xd8 && data[2] == 0xff &&
            data[^2] == 0xff && data[^1] == 0xd9) return ".jpg";
        if (data.Length >= 45 && data[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) &&
            BinaryPrimitives.ReadUInt32BigEndian(data.Slice(8, 4)) == 13 && data.Slice(12, 4).SequenceEqual("IHDR"u8) &&
            BinaryPrimitives.ReadUInt32BigEndian(data.Slice(16, 4)) > 0 && BinaryPrimitives.ReadUInt32BigEndian(data.Slice(20, 4)) > 0 &&
            data[^12..].SequenceEqual(new byte[] { 0, 0, 0, 0, 73, 69, 78, 68, 174, 66, 96, 130 })) return ".png";
        if (data.Length >= 20 && data[..4].SequenceEqual("RIFF"u8) && data.Slice(8, 4).SequenceEqual("WEBP"u8) &&
            BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(4, 4)) == data.Length - 8 &&
            (data.Slice(12, 4).SequenceEqual("VP8 "u8) || data.Slice(12, 4).SequenceEqual("VP8L"u8) ||
             data.Slice(12, 4).SequenceEqual("VP8X"u8))) return ".webp";
        return null;
    }

    private static bool MatchesMediaType(string extension, string mediaType) => extension switch
    {
        ".jpg" => mediaType == "image/jpeg",
        ".png" => mediaType == "image/png",
        ".webp" => mediaType == "image/webp",
        _ => false
    };

    private static string ContentType(string extension) => extension switch
    {
        ".jpg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => "application/octet-stream"
    };
}
