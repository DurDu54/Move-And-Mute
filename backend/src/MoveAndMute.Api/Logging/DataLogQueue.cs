using System.Threading.Channels;
using MoveAndMute.Infrastructure.Persistence;

namespace MoveAndMute.Api.Logging;

public sealed class DataLogQueue
{
    private readonly Channel<DataLog> channel = Channel.CreateBounded<DataLog>(new BoundedChannelOptions(4096)
    {
        FullMode = BoundedChannelFullMode.Wait,
        SingleReader = true,
        SingleWriter = false,
        AllowSynchronousContinuations = false
    });

    public bool TryWrite(DataLog log) => channel.Writer.TryWrite(log);
    public bool TryRead(out DataLog log) => channel.Reader.TryRead(out log!);
    public IAsyncEnumerable<DataLog> ReadAllAsync(CancellationToken cancellationToken) =>
        channel.Reader.ReadAllAsync(cancellationToken);
}
