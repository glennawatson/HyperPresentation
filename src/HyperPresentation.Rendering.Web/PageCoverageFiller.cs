// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Rendering.Web;

/// <summary>
/// Fills glyph outlines with a canvas the page keeps in memory. A browser fills a path in native code, where the program's own
/// fill is interpreted and takes about a hundred times as long. It needs no GPU. It only passes each call to the page, so it
/// has nothing a test outside a browser can run: the tests that run in a browser cover it.
/// </summary>
[ExcludeFromCodeCoverage]
[DebuggerDisplay("PageCoverageFiller")]
public sealed class PageCoverageFiller : ICoverageFiller, IDisposable
{
    /// <summary>The filler's state in the page, made the first time a glyph is filled.</summary>
    private JSObject? _state;

    /// <summary>One once the filler is disposed.</summary>
    private int _disposed;

    /// <inheritdoc/>
    public bool TryFill(ReadOnlySpan<float> edges, float shiftX, float shiftY, int width, int height, Span<byte> coverage)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return false;
        }

        _state ??= NativeMethods.CoverageOpen();

        // The interop passes a view of memory only as a span that could be written; the page only reads the edges.
        var bytes = MemoryMarshal.AsBytes(edges);
        var readable = MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(bytes), bytes.Length);
        return NativeMethods.CoverageFill(_state, readable, shiftX, shiftY, width, height, coverage);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            _state?.Dispose();
        }
    }
}
