// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Pipes;
using System.Text.Json;
using HyperPresentation.App.State;

namespace HyperPresentation.App.Lifecycle;

/// <summary>Opens the pipe between two starts of an app, and sends and reads on it.</summary>
[System.Runtime.Versioning.UnsupportedOSPlatform("browser")] // A page has no pipes, and one tab cannot hand a launch to another.
internal static class InstancePipes
{
    /// <summary>Makes the pipe later launches connect to.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The pipe.</returns>
    internal static NamedPipeServerStream CreatePipe(string name) =>
        new(name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

    /// <summary>Hands the arguments to the running launch.</summary>
    /// <param name="name">The pipe's name.</param>
    /// <param name="arguments">The arguments.</param>
    /// <param name="cancellationToken">Cancels the hand over.</param>
    /// <returns>A task that ends when they are sent.</returns>
    internal static async Task SendAsync(string name, string[] arguments, CancellationToken cancellationToken)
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
    internal static async Task<string[]?> ReadAsync(Stream pipe, byte[] buffer, CancellationToken cancellationToken)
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
}
