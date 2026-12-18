// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HyperPresentation.App.State;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.App.Lifecycle;

/// <summary>
/// Keeps one running copy of an app for each person: the first launch holds a lock file and listens on a pipe, and a later launch hands
/// its arguments over and ends. The same on Linux, Windows and macOS; the pipe takes the running person alone.
/// </summary>
[DebuggerDisplay("SingleInstance")]
public sealed class SingleInstance : IAsyncDisposable
{
    /// <summary>The most bytes one launch may hand over.</summary>
    private const int MostBytes = 64 * 1024;

    /// <summary>The characters of the pipe's name, short enough for the path of a Unix socket.</summary>
    private const int NameLength = 20;

    /// <summary>The bytes of the lock file's buffer.</summary>
    private const int LockBuffer = 1;

    /// <summary>The lock that makes this launch the first; releasing it lets a later one take over.</summary>
    private readonly FileStream _lock;

    /// <summary>Signals each later launch.</summary>
    private readonly Signal<string[]> _launches = new();

    /// <summary>Ends the listening.</summary>
    private readonly CancellationTokenSource _ended = new();

    /// <summary>The listening, which ends when the instance does.</summary>
    private readonly Task _listening;

    /// <summary>Initializes a new instance of the <see cref="SingleInstance"/> class.</summary>
    /// <param name="held">The lock held.</param>
    /// <param name="pipeName">The pipe's name.</param>
    private SingleInstance(FileStream held, string pipeName)
    {
        _lock = held;
        _listening = ListenAsync(CreatePipe(pipeName), _ended.Token);
    }

    /// <summary>
    /// Gets the arguments of each later launch. They are signalled on a thread of the pool: move to the window's thread through
    /// its synchronization context before touching the window.
    /// </summary>
    public IObservable<string[]> Launches => _launches;

    /// <summary>Makes this launch the running one among those using a folder, or hands its arguments to the one that runs.</summary>
    /// <param name="applicationId">The app's id.</param>
    /// <param name="arguments">The arguments this launch was given.</param>
    /// <param name="folder">The folder of the lock file, which is the person's own: the state folder of the app.</param>
    /// <param name="cancellationToken">Cancels the hand over, whose time it also limits.</param>
    /// <returns>The instance to keep while the app runs, or <see langword="null"/> when another runs and was told.</returns>
    /// <exception cref="IOException">The lock file cannot be made.</exception>
    public static async Task<SingleInstance?> StartAsync(string applicationId, string[] arguments, string folder, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentException.ThrowIfNullOrEmpty(folder);
        _ = Directory.CreateDirectory(folder);
        var name = PipeNameOf(folder, applicationId);
        var path = Path.Combine(folder, "instance.lock");
        FileStream held;
        try
        {
            held = new(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, LockBuffer);
        }
        catch (IOException) when (File.Exists(path))
        {
            await SendAsync(name, arguments, cancellationToken).ConfigureAwait(false);
            return null;
        }

        return new(held, name);
    }

    /// <summary>Gets the name of the pipe of an app and person.</summary>
    /// <param name="folder">The folder of the lock, which is the person's own.</param>
    /// <param name="applicationId">The app's id.</param>
    /// <returns>The name.</returns>
    public static string PipeNameOf(string folder, string applicationId) =>
        $"hp-{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{Path.GetFullPath(folder)}\n{applicationId}"))).AsSpan(0, NameLength)}";

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await _ended.CancelAsync().ConfigureAwait(false);
        await _listening.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _launches.OnCompleted();
        _launches.Dispose();
        _ended.Dispose();
        await _lock.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>Makes the pipe later launches connect to.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The pipe.</returns>
    private static NamedPipeServerStream CreatePipe(string name) =>
        new(name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

    /// <summary>Hands the arguments to the running launch.</summary>
    /// <param name="name">The pipe's name.</param>
    /// <param name="arguments">The arguments.</param>
    /// <param name="cancellationToken">Cancels the hand over.</param>
    /// <returns>A task that ends when they are sent.</returns>
    private static async Task SendAsync(string name, string[] arguments, CancellationToken cancellationToken)
    {
        var pipe = new NamedPipeClientStream(".", name, PipeDirection.Out, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        await using (pipe.ConfigureAwait(false))
        {
            await pipe.ConnectAsync(cancellationToken).ConfigureAwait(false);
            await JsonSerializer.SerializeAsync(pipe, arguments, AppStateJson.Default.StringArray, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Takes one later launch's arguments.</summary>
    /// <param name="pipe">The connected pipe.</param>
    /// <param name="buffer">Where the bytes are gathered.</param>
    /// <param name="cancellationToken">Ends the read.</param>
    /// <returns>The arguments, or <see langword="null"/> when what arrived is not them.</returns>
    private static async Task<string[]?> ReadAsync(Stream pipe, byte[] buffer, CancellationToken cancellationToken)
    {
        var read = await pipe.ReadAtLeastAsync(buffer, buffer.Length, false, cancellationToken).ConfigureAwait(false);
        if (read == buffer.Length)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(buffer.AsSpan(0, read), AppStateJson.Default.StringArray);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Takes later launches until the instance ends.</summary>
    /// <param name="pipe">The pipe made before the constructor returned, so a launch never finds none.</param>
    /// <param name="cancellationToken">Ends the listening.</param>
    /// <returns>A task that ends with the listening.</returns>
    private async Task ListenAsync(NamedPipeServerStream pipe, CancellationToken cancellationToken)
    {
        var buffer = new byte[MostBytes];
        await using (pipe.ConfigureAwait(false))
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await pipe.WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    if (await ReadAsync(pipe, buffer, cancellationToken).ConfigureAwait(false) is { } arguments)
                    {
                        _launches.OnNext(arguments);
                    }
                }
                catch (IOException)
                {
                    // The other launch ended part way; the next one is still wanted.
                }

                pipe.Disconnect();
            }
        }
    }
}
