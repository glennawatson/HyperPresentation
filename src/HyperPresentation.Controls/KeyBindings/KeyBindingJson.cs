// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>
/// Reads and writes <c>.key.json</c> files as UTF-8, from a span, a stream or a file. The format is an object with a <c>version</c>
/// and a list of <c>bindings</c>; each binding has an <c>action</c> id and may have <c>chords</c>, <c>label</c>, <c>category</c>,
/// <c>description</c> and <c>scope</c>. Fields the reader does not know are skipped, so newer files still load.
/// </summary>
public static class KeyBindingJson
{
    /// <summary>The largest file read: four mebibytes.</summary>
    private const int LimitBytes = 4 * 1024 * 1024;

    /// <summary>Gets the version of the format this code writes and the newest it reads.</summary>
    public static int CurrentVersion { get; } = 1;

    /// <summary>Gets the largest file read, in bytes, so a wrong file cannot fill memory.</summary>
    public static int MaxBytes { get; } = LimitBytes;

    /// <summary>Reads a file, stopping at the first problem.</summary>
    /// <param name="utf8">The UTF-8 bytes.</param>
    /// <param name="file">The file, when it is valid.</param>
    /// <param name="error">The first problem, when it is not.</param>
    /// <returns><see langword="true"/> when the bytes are a valid file.</returns>
    public static bool TryRead(ReadOnlySpan<byte> utf8, [NotNullWhen(true)] out KeyBindingFile? file, [NotNullWhen(false)] out KeyBindingError? error)
    {
        var errors = new List<KeyBindingError>(1);
        var read = KeyBindingReader.Parse(utf8, errors, false);
        file = errors.Count == 0 ? read : null;
        error = errors.Count == 0 ? null : errors[0];
        return errors.Count == 0;
    }

    /// <summary>Reads a file, stopping at the first problem.</summary>
    /// <param name="utf8">The UTF-8 bytes.</param>
    /// <returns>The file.</returns>
    /// <exception cref="KeyBindingFormatException">The bytes are not a valid file; the exception names the line and the action.</exception>
    public static KeyBindingFile Read(ReadOnlySpan<byte> utf8) =>
        TryRead(utf8, out var file, out var error) ? file : throw new KeyBindingFormatException(error);

    /// <summary>Reads a file, skipping each entry that has a problem and reporting it, so one typo does not lose a person's other changes.</summary>
    /// <param name="utf8">The UTF-8 bytes.</param>
    /// <returns>The entries that could be read and the problems found.</returns>
    public static KeyBindingRead ReadLenient(ReadOnlySpan<byte> utf8)
    {
        var errors = new List<KeyBindingError>();
        var file = KeyBindingReader.Parse(utf8, errors, true);
        return new(file, [.. errors]);
    }

    /// <summary>Reads a file from a stream, stopping at the first problem.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    /// <returns>The file.</returns>
    /// <exception cref="KeyBindingFormatException">The stream does not hold a valid file.</exception>
    public static async ValueTask<KeyBindingFile> ReadAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var bytes = await PooledBytes.ReadAsync(stream, MaxBytes, cancellationToken).ConfigureAwait(false);
        return Read(bytes.Span);
    }

    /// <summary>Reads a file from a stream, skipping each entry that has a problem and reporting it.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    /// <returns>The entries that could be read and the problems found.</returns>
    public static async ValueTask<KeyBindingRead> ReadLenientAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var bytes = await PooledBytes.ReadAsync(stream, MaxBytes, cancellationToken).ConfigureAwait(false);
        return ReadLenient(bytes.Span);
    }

    /// <summary>Reads a file from disk, stopping at the first problem.</summary>
    /// <param name="path">The path of the file.</param>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    /// <returns>The file.</returns>
    /// <exception cref="KeyBindingFormatException">The file is not valid.</exception>
    public static async ValueTask<KeyBindingFile> ReadFileAsync([StringLength(int.MaxValue, MinimumLength = 1)] string path, CancellationToken cancellationToken)
    {
        var stream = OpenRead(path);
        await using (stream.ConfigureAwait(false))
        {
            return await ReadAsync(stream, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Reads a file from disk, skipping each entry that has a problem and reporting it.</summary>
    /// <param name="path">The path of the file.</param>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    /// <returns>The entries that could be read and the problems found.</returns>
    public static async ValueTask<KeyBindingRead> ReadLenientFileAsync([StringLength(int.MaxValue, MinimumLength = 1)] string path, CancellationToken cancellationToken)
    {
        var stream = OpenRead(path);
        await using (stream.ConfigureAwait(false))
        {
            return await ReadLenientAsync(stream, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Writes a file as UTF-8.</summary>
    /// <param name="file">The file.</param>
    /// <param name="destination">Where the bytes go.</param>
    public static void Write(KeyBindingFile file, IBufferWriter<byte> destination)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(destination);
        KeyBindingWriter.Write(file, destination);
    }

    /// <summary>Writes a file to a stream.</summary>
    /// <param name="file">The file.</param>
    /// <param name="stream">The stream.</param>
    /// <param name="cancellationToken">The token that cancels the write.</param>
    /// <returns>A task that ends when the bytes are written.</returns>
    public static async ValueTask WriteAsync(KeyBindingFile file, Stream stream, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var buffer = new ArrayBufferWriter<byte>();
        Write(file, buffer);
        await stream.WriteAsync(buffer.WrittenMemory, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Writes a file to disk. The bytes go to a temporary file beside it first, so a crash never leaves half a file.</summary>
    /// <param name="file">The file.</param>
    /// <param name="path">The path of the file.</param>
    /// <param name="cancellationToken">The token that cancels the write.</param>
    /// <returns>A task that ends when the file is written.</returns>
    public static async ValueTask WriteFileAsync(KeyBindingFile file, [StringLength(int.MaxValue, MinimumLength = 1)] string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        var temporary = $"{path}.tmp";
        var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None, 1, FileOptions.Asynchronous);
        await using (stream.ConfigureAwait(false))
        {
            await WriteAsync(file, stream, cancellationToken).ConfigureAwait(false);
        }

        File.Move(temporary, path, true);
    }

    /// <summary>Opens a file for reading in the way a read of the whole file wants.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The stream.</returns>
    private static FileStream OpenRead(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        return new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1, FileOptions.Asynchronous | FileOptions.SequentialScan);
    }
}
