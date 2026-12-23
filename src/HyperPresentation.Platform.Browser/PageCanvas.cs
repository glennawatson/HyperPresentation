// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using HyperPresentation.Rendering.Web;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// A canvas of the real page. It only passes each call to the page, so it has nothing a test outside a browser can run: the tests
/// that run in a browser cover it, and the window's logic is tested with a canvas of their own.
/// </summary>
[ExcludeFromCodeCoverage]
[DebuggerDisplay("PageCanvas")]
public sealed class PageCanvas : IBrowserCanvas
{
    /// <summary>The numbers the page writes for a size or for the preferences.</summary>
    private const int Triple = 3;

    /// <summary>The window's state in the page.</summary>
    private readonly JSObject _state;

    /// <summary>Whether the canvas keeps its frame after the browser shows it, so a test can read it back.</summary>
    private readonly bool _keepsFrame;

    /// <summary>One once the canvas is disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="PageCanvas"/> class.</summary>
    /// <param name="state">The window's state in the page.</param>
    /// <param name="keepsFrame">Whether the canvas keeps its frame after the browser shows it.</param>
    private PageCanvas(JSObject state, bool keepsFrame)
    {
        _state = state;
        _keepsFrame = keepsFrame;
    }

    /// <inheritdoc/>
    public bool IsApple => NativeMethods.IsApple();

    /// <summary>Loads the page's half of the window and of the GPU device. Call it once, before the first <see cref="Attach(string)"/>.</summary>
    /// <param name="cancellationToken">Cancels the load.</param>
    /// <returns>A task that completes when canvases can be attached.</returns>
    public static async Task LoadAsync(CancellationToken cancellationToken)
    {
        await EmbeddedModules.ImportAsync(NativeMethods.Module, typeof(PageCanvas).Assembly, "HyperPresentation.Platform.Browser.Browser.js", cancellationToken).ConfigureAwait(false);
        await PageQuadDevice.LoadAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Finds the canvas element with an id, or makes one that fills the page when there is none.</summary>
    /// <param name="id">The element's id.</param>
    /// <returns>The canvas.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PageCanvas Attach(string id) => Attach(id, keepsFrame: false);

    /// <summary>Finds the canvas element with an id, or makes one that fills the page when there is none.</summary>
    /// <param name="id">The element's id.</param>
    /// <param name="keepsFrame">Whether the canvas keeps its frame after the browser shows it, so a test can read it back. It costs a copy of each frame.</param>
    /// <returns>The canvas.</returns>
    public static PageCanvas Attach(string id, bool keepsFrame)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return new(NativeMethods.Attach(id), keepsFrame);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Listen(Action turn) => NativeMethods.Listen(_state, turn);

    /// <inheritdoc/>
    public BrowserMetrics Measure()
    {
        Span<double> numbers = stackalloc double[Triple];
        NativeMethods.Size(_state, numbers);
        return BrowserMetrics.From(numbers[0], numbers[1], numbers[2]);
    }

    /// <inheritdoc/>
    public SystemPreferences ReadPreferences()
    {
        Span<double> numbers = stackalloc double[Triple];
        NativeMethods.Preferences(numbers);
        return BrowserPreferences.From(numbers[0] > 0, numbers[1] > 0, numbers[^1] > 0, NativeMethods.Locale());
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ReadEvents(Span<double> records) => NativeMethods.ReadEvents(_state, records);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string TextOf(int index) => NativeMethods.TextOf(_state, index);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ReleaseTexts() => NativeMethods.ReleaseTexts(_state);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RequestFrame() => NativeMethods.RequestFrame(_state);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Wake() => NativeMethods.Wake(_state);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetTitle(string title) => NativeMethods.SetTitle(title);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void StartTextInput(TextInputArea caret, string inputMode) => NativeMethods.StartTextInput(_state, caret.X, caret.Y, caret.Height, inputMode);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void MoveTextInput(TextInputArea caret) => NativeMethods.MoveTextInput(_state, caret.X, caret.Y, caret.Height);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void StopTextInput() => NativeMethods.StopTextInput(_state);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetCursor(string cursor) => NativeMethods.SetCursor(_state, cursor);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetFullScreen(bool on) => NativeMethods.SetFullScreen(_state, on);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Focus() => NativeMethods.Focus(_state);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetClipboardText(string text) => NativeMethods.SetClipboardText(text);

    /// <inheritdoc/>
    public void Present(ReadOnlySpan<byte> pixels, SurfaceSize size, int stride)
    {
        if (size.IsEmpty || Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        // The page only reads the pixels; the interop passes a view of memory only as a span that could be written.
        NativeMethods.Present(_state, size.Width, size.Height, stride, MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(pixels), pixels.Length));
    }

    /// <inheritdoc/>
    public async Task<BrowserFile[]> PickFilesAsync(bool multiple, string accept, CancellationToken cancellationToken)
    {
        var count = await NativeMethods.PickFilesAsync(_state, multiple, accept).WaitAsync(cancellationToken).ConfigureAwait(true);
        var files = new BrowserFile[count];
        for (var index = 0; index < count; index++)
        {
            var bytes = new byte[NativeMethods.PickedSize(_state, index)];
            NativeMethods.ReadPicked(_state, index, bytes);
            files[index] = new(NativeMethods.PickedName(_state, index), bytes);
        }

        NativeMethods.ReleasePicked(_state);
        return files;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IAriaPage CreateAriaPage() => new PageAria(NativeMethods.AriaAttach(_state));

    /// <inheritdoc/>
    public IQuadDevice? CreateGpuDevice(RenderBackendKind kind)
    {
        using var canvas = NativeMethods.CanvasOf(_state);
        return PageQuadDevice.TryCreate(canvas, kind, _keepsFrame);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        NativeMethods.Detach(_state);
        _state.Dispose();
    }
}
