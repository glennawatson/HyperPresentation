// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Web;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>
/// A canvas with no page: a test queues the events a page would write, calls the window as the page would, and reads what the
/// window asked of the page.
/// </summary>
internal sealed class FakeCanvas : IBrowserCanvas
{
    /// <summary>The width the canvas has unless a test changes it.</summary>
    internal const int DefaultWidth = 200;

    /// <summary>The height the canvas has unless a test changes it.</summary>
    internal const int DefaultHeight = 100;

    /// <summary>The event records that wait to be read.</summary>
    private readonly Queue<double> _events = new();

    /// <summary>The texts the waiting events name.</summary>
    private readonly List<string> _texts = [];

    /// <summary>What the window gave to be called with.</summary>
    private Action? _turn;

    /// <inheritdoc/>
    public bool IsApple { get; init; }

    /// <summary>Gets a value indicating whether the page refuses the window's listener, as a page that has gone does.</summary>
    public bool FailsToListen { get; init; }

    /// <summary>Gets or sets the size and scale the canvas measures.</summary>
    public BrowserMetrics Metrics { get; set; } = new(new(DefaultWidth, DefaultHeight), 1);

    /// <summary>Gets or sets the preferences the page reports.</summary>
    public SystemPreferences Preferences { get; set; } = BrowserPreferences.From(dark: false, contrast: false, reducedMotion: false, "en-AU");

    /// <summary>Gets or sets the WebGL 2 device the canvas gives, or <see langword="null"/> for a browser with none.</summary>
    public RecordingQuadDevice? Device { get; set; }

    /// <summary>Gets or sets the WebGPU device the canvas gives, or <see langword="null"/> for a browser with none.</summary>
    public RecordingQuadDevice? ModernDevice { get; set; }

    /// <summary>Gets the files the person picks in the chooser.</summary>
    public List<BrowserFile> Picked { get; } = [];

    /// <summary>Gets the files handed to the person as downloads.</summary>
    public List<BrowserFile> Downloads { get; } = [];

    /// <summary>Gets what completes when the first file is handed to the person.</summary>
    public TaskCompletionSource Downloaded { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Gets the ARIA mirror the canvas gives.</summary>
    public FakeAriaPage Aria { get; } = new();

    /// <summary>Gets the calls the window made on the page, each as its name and arguments.</summary>
    public List<string> Calls { get; } = [];

    /// <inheritdoc/>
    public string Place { get; set; } = string.Empty;

    /// <summary>Gets the files of each drop that waits, the first dropped first.</summary>
    public Queue<BrowserFile[]> Dropped { get; } = [];

    /// <summary>Gets the frames the CPU showed, each as its size.</summary>
    public List<SurfaceSize> Presented { get; } = [];

    /// <summary>Gets a value indicating whether the canvas was disposed.</summary>
    public bool IsDisposed { get; private set; }

    /// <summary>Gets a value indicating whether the window is listening to the page.</summary>
    public bool IsListening => _turn is not null;

    /// <inheritdoc/>
    public void Listen(Action turn) => _turn = FailsToListen ? throw new InvalidOperationException("The page refused the listener.") : turn;

    /// <inheritdoc/>
    public BrowserMetrics Measure() => Metrics;

    /// <inheritdoc/>
    public SystemPreferences ReadPreferences() => Preferences;

    /// <inheritdoc/>
    public int ReadEvents(Span<double> records)
    {
        var count = 0;
        while (count + BrowserEvent.Length <= records.Length && _events.Count >= BrowserEvent.Length)
        {
            for (var at = 0; at < BrowserEvent.Length; at++)
            {
                records[count] = _events.Dequeue();
                count++;
            }
        }

        return count;
    }

    /// <inheritdoc/>
    public string TextOf(int index) => index >= 0 && index < _texts.Count ? _texts[index] : string.Empty;

    /// <inheritdoc/>
    public void ReleaseTexts()
    {
        if (_events.Count == 0)
        {
            _texts.Clear();
        }
    }

    /// <inheritdoc/>
    public void RequestFrame() => Calls.Add("frame");

    /// <inheritdoc/>
    public void Wake() => Calls.Add("wake");

    /// <inheritdoc/>
    public void SetTitle(string title) => Calls.Add($"title {title}");

    /// <inheritdoc/>
    public void StartTextInput(TextInputArea caret, string inputMode) => Calls.Add($"text at {caret.X} {caret.Y} {caret.Height} [{inputMode}]");

    /// <inheritdoc/>
    public void MoveTextInput(TextInputArea caret) => Calls.Add($"caret at {caret.X} {caret.Y} {caret.Height}");

    /// <inheritdoc/>
    public void StopTextInput() => Calls.Add("text stopped");

    /// <inheritdoc/>
    public void SetCursor(string cursor) => Calls.Add($"cursor {cursor}");

    /// <inheritdoc/>
    public void SetFullScreen(bool on) => Calls.Add($"fullscreen {on}");

    /// <inheritdoc/>
    public void Focus() => Calls.Add("focus");

    /// <inheritdoc/>
    public void SetClipboardText(string text) => Calls.Add($"copy {text}");

    /// <inheritdoc/>
    public void Present(ReadOnlySpan<byte> pixels, SurfaceSize size, int stride) => Presented.Add(size);

    /// <inheritdoc/>
    public void SetPlace(string place)
    {
        Place = place;
        Calls.Add($"place {place}");
    }

    /// <inheritdoc/>
    public void KeepOpen() => Calls.Add("keep open");

    /// <inheritdoc/>
    public BrowserFile[] TakeDroppedFiles() => Dropped.TryDequeue(out var files) ? files : [];

    /// <inheritdoc/>
    public void Download(string name, ReadOnlySpan<byte> bytes)
    {
        Downloads.Add(new(name, bytes.ToArray()));
        _ = Downloaded.TrySetResult();
    }

    /// <inheritdoc/>
    public Task<BrowserFile[]> PickFilesAsync(bool multiple, string accept, CancellationToken cancellationToken)
    {
        Calls.Add($"pick {multiple} [{accept}]");
        return Task.FromResult<BrowserFile[]>([.. Picked]);
    }

    /// <inheritdoc/>
    public IAriaPage CreateAriaPage() => Aria;

    /// <inheritdoc/>
    public IQuadDevice? CreateGpuDevice(RenderBackendKind kind) => kind == RenderBackendKind.WebGpu ? ModernDevice : Device;

    /// <inheritdoc/>
    public void Dispose() => IsDisposed = true;

    /// <summary>Queues an event as the page writes one.</summary>
    /// <param name="kind">What happened.</param>
    /// <param name="values">The event's values, in order; the ones left out are 0.</param>
    internal void Queue(BrowserEventKind kind, params ReadOnlySpan<double> values)
    {
        _events.Enqueue((double)kind);
        for (var at = 0; at < BrowserEvent.Length - 1; at++)
        {
            _events.Enqueue(at < values.Length ? values[at] : 0);
        }
    }

    /// <summary>Keeps a text for an event to name.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text's number.</returns>
    internal int Text(string text)
    {
        _texts.Add(text);
        return _texts.Count - 1;
    }

    /// <summary>Calls the window as the page does when it has something for it.</summary>
    internal void Turn() => _turn?.Invoke();
}
