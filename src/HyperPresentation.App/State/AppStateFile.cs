// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace HyperPresentation.App.State;

/// <summary>
/// Reads and writes a value as a JSON file through generated type information, so nothing is found by reflection. A write replaces the
/// file in one step, so a reader sees the old value or the new and never a part of one.
/// </summary>
public static class AppStateFile
{
    /// <summary>The bytes a file is read and written through.</summary>
    private const int BufferSize = 4096;

    /// <summary>Reads a value.</summary>
    /// <typeparam name="T">The value's type.</typeparam>
    /// <param name="path">The file.</param>
    /// <param name="typeInfo">The type's generated information.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The value, or <see langword="default"/> when there is no file or it does not hold the value.</returns>
    public static async Task<T?> ReadAsync<T>(string path, JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentNullException.ThrowIfNull(typeInfo);
        try
        {
            T? value;
            var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, BufferSize, FileOptions.Asynchronous);
            await using (stream.ConfigureAwait(false))
            {
                value = await JsonSerializer.DeserializeAsync(stream, typeInfo, cancellationToken).ConfigureAwait(false);
            }

            return value;
        }
        catch (Exception problem) when (problem is FileNotFoundException or DirectoryNotFoundException or JsonException)
        {
            return default;
        }
    }

    /// <summary>Writes a value, making the file's folder when it is not there.</summary>
    /// <typeparam name="T">The value's type.</typeparam>
    /// <param name="path">The file.</param>
    /// <param name="value">The value.</param>
    /// <param name="typeInfo">The type's generated information.</param>
    /// <param name="cancellationToken">Cancels the write, which leaves the file as it was.</param>
    /// <returns>A task that ends when the file holds the value.</returns>
    public static async Task WriteAsync<T>(string path, T value, JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentNullException.ThrowIfNull(typeInfo);
        var full = Path.GetFullPath(path);
        var folder = Path.GetDirectoryName(full)!;
        if (!Directory.Exists(folder))
        {
            _ = Directory.CreateDirectory(folder);
        }

        var next = $"{full}.{Path.GetRandomFileName()}";
        try
        {
            var stream = new FileStream(next, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, FileOptions.Asynchronous);
            await using (stream.ConfigureAwait(false))
            {
                await JsonSerializer.SerializeAsync(stream, value, typeInfo, cancellationToken).ConfigureAwait(false);
            }

            File.Move(next, full, true);
        }
        finally
        {
            File.Delete(next);
        }
    }
}
