using System.Buffers.Binary;
using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SmashIt.Core.Shell;

/// <summary>
/// One Smash It window, for the macOS and Linux app: a file manager starts the app once per selected file, and every
/// launch after the first hands its files to the first one and exits. (The Windows app relies on the Windows App SDK.)
/// </summary>
/// <remarks>
/// The first instance holds a lock file, released by the system even after a crash, and listens on a named pipe (a
/// Unix socket). Both live in the user's own folder, and the pipe refuses other accounts.
/// </remarks>
public sealed class PrimaryInstance : IDisposable
{
    /// <summary>More than any real selection of files: a message beyond this is refused, not read.</summary>
    private const int MaxMessageBytes = 16 * 1024 * 1024;

    /// <summary>macOS allows 104 bytes for a socket's path, its end marker included; Linux, 108.</summary>
    private const int MaxSocketPathBytes = 103;

    private const byte Received = 1;

    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(5);

    private readonly FileStream? _lock;
    private readonly CancellationTokenSource _closing = new();
    private readonly Lock _gate = new();
    private readonly List<string[]> _pending = [];
    private Action<string[]>? _receiver;

    private PrimaryInstance(FileStream? held, string pipe)
    {
        _lock = held;
        if (held is null) return;
        try
        {
            // Listening before this returns: a launch right behind this one finds it.
            var server = Listen(pipe);
            _ = Task.Run(() => AcceptAsync(server, pipe));
        }
        catch (Exception ex) when (IsUnavailable(ex))
        {
            // No pipe here: later launches open their own window.
        }
    }

    /// <summary>
    /// The first instance, which goes on to show its window; or <c>null</c> when a running one received
    /// <paramref name="paths"/> and this process should exit.
    /// </summary>
    /// <param name="folder">A folder of the user's own, the same for every launch.</param>
    public static PrimaryInstance? TryBecomePrimary(string folder, IReadOnlyList<string> paths)
    {
        var pipe = PipeName(folder);
        // The other window may be closing: then the lock is free the second time.
        for (var attempt = 0; attempt < 2; attempt++)
        {
            FileStream? held;
            try
            {
                Directory.CreateDirectory(folder);
                held = new FileStream(Path.Combine(folder, "instance.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException)
            {
                held = null; // another instance has it
            }
            catch (UnauthorizedAccessException)
            {
                break;
            }
            if (held is not null) return new PrimaryInstance(held, pipe);
            if (TryForward(pipe, paths)) return null;
        }
        // It doesn't answer: a second window rather than lost files.
        return new PrimaryInstance(null, pipe);
    }

    /// <summary>
    /// Called once the window is ready. Launches forwarded earlier are delivered right away, later ones as they come
    /// (on a background thread: <paramref name="receiver"/> dispatches to the UI).
    /// </summary>
    public void OnLaunchForwarded(Action<string[]> receiver)
    {
        lock (_gate)
        {
            _receiver = receiver;
            foreach (var paths in _pending) receiver(paths);
            _pending.Clear();
        }
    }

    public void Dispose()
    {
        _closing.Cancel();
        _lock?.Dispose();
    }

    /// <summary>
    /// On macOS and Linux, a socket next to the lock file, or in the temporary folder when that path is too long for
    /// one; on Windows (development), a name. The last two are made from the folder.
    /// </summary>
    private static string PipeName(string folder)
    {
        var name = "SmashIt-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(folder)))[..16];
        if (OperatingSystem.IsWindows()) return name;
        var socket = Path.Combine(folder, "instance.sock");
        return Encoding.UTF8.GetByteCount(socket) <= MaxSocketPathBytes ? socket : Path.Combine(Path.GetTempPath(), name);
    }

    private static NamedPipeServerStream Listen(string pipe) => new(
        pipe, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances, PipeTransmissionMode.Byte,
        PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

    private async Task AcceptAsync(NamedPipeServerStream server, string pipe)
    {
        try
        {
            while (true)
            {
                await server.WaitForConnectionAsync(_closing.Token);
                var connected = server;
                // The next one listens before this one is served: 40 selected files are 40 launches at once.
                server = Listen(pipe);
                _ = ReceiveAsync(connected);
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException || IsUnavailable(ex))
        {
            await server.DisposeAsync();
        }
    }

    private async Task ReceiveAsync(NamedPipeServerStream client)
    {
        await using (client)
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_closing.Token);
                timeout.CancelAfter(AnswerTimeout);
                var header = new byte[4];
                await client.ReadExactlyAsync(header, timeout.Token);
                var length = BinaryPrimitives.ReadInt32LittleEndian(header);
                if (length is < 0 or > MaxMessageBytes) return;
                var message = new byte[length];
                await client.ReadExactlyAsync(message, timeout.Token);
                if (JsonSerializer.Deserialize<string[]>(message) is not { } paths) return;
                Deliver(paths);
                await client.WriteAsync(new[] { Received }, timeout.Token);
            }
            catch (Exception ex) when (ex is OperationCanceledException or JsonException || IsUnavailable(ex))
            {
                // A launch that gave up or sent something else: nothing to open.
            }
        }
    }

    private void Deliver(string[] paths)
    {
        lock (_gate)
        {
            if (_receiver is { } receiver) receiver(paths);
            else _pending.Add(paths);
        }
    }

    private static bool TryForward(string pipe, IReadOnlyList<string> paths)
    {
        try
        {
            // Relative paths are relative to this launch, not to the running instance.
            var message = JsonSerializer.SerializeToUtf8Bytes(paths.Select(Path.GetFullPath).ToArray());
            if (message.Length > MaxMessageBytes) return false;
            // Not on the UI thread's context: this blocks until the answer.
            return Task.Run(async () =>
            {
                using var timeout = new CancellationTokenSource(AnswerTimeout);
                await using var client = new NamedPipeClientStream(
                    ".", pipe, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await client.ConnectAsync(timeout.Token);
                var header = new byte[4];
                BinaryPrimitives.WriteInt32LittleEndian(header, message.Length);
                await client.WriteAsync(header, timeout.Token);
                await client.WriteAsync(message, timeout.Token);
                var answer = new byte[1];
                return await client.ReadAsync(answer, timeout.Token) == 1 && answer[0] == Received;
            }).GetAwaiter().GetResult();
        }
        catch (Exception ex) when (ex is OperationCanceledException or ArgumentException || IsUnavailable(ex))
        {
            return false;
        }
    }

    /// <summary>What pipes and sockets throw when the other side is gone, refused, or can't exist here.</summary>
    private static bool IsUnavailable(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or TimeoutException or ObjectDisposedException
            or System.Net.Sockets.SocketException or ArgumentOutOfRangeException or PlatformNotSupportedException;
}
