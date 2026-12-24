// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Web;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// The canvas of a page and what a window asks of the page round it. <see cref="PageCanvas"/> answers with a real page; a test gives
/// a <see cref="BrowserWindow"/> its own to send it events and see what it asks for. Every call belongs to the page's thread.
/// </summary>
public interface IBrowserCanvas : IDisposable
{
    /// <summary>Gets a value indicating whether the page runs on an Apple system, whose keys and button order the controls then follow.</summary>
    bool IsApple { get; }

    /// <summary>Gets the place in the app the page's address names: the part after its <c>#</c>.</summary>
    string Place { get; }

    /// <summary>Starts the page telling the window that it has something to read.</summary>
    /// <param name="turn">Called by the page each time events wait, a frame is due or a rest has passed.</param>
    void Listen(Action turn);

    /// <summary>Measures the canvas.</summary>
    /// <returns>Its size in device pixels and its scale.</returns>
    BrowserMetrics Measure();

    /// <summary>Reads what the person prefers, as the page reports it now.</summary>
    /// <returns>The preferences.</returns>
    SystemPreferences ReadPreferences();

    /// <summary>Takes the events that wait, as many whole records as fit.</summary>
    /// <param name="records">Receives the records, <see cref="BrowserEvent.Length"/> numbers each.</param>
    /// <returns>The numbers written, or 0 when none wait.</returns>
    int ReadEvents(Span<double> records);

    /// <summary>Gets a text an event names, such as a key's name or what was pasted.</summary>
    /// <param name="index">The text's number in the event.</param>
    /// <returns>The text.</returns>
    string TextOf(int index);

    /// <summary>Lets go of the texts of the events read so far.</summary>
    void ReleaseTexts();

    /// <summary>Asks the page for one turn when the display is ready for a frame.</summary>
    void RequestFrame();

    /// <summary>Asks the page for one turn soon.</summary>
    void Wake();

    /// <summary>Sets the page's title.</summary>
    /// <param name="title">The title.</param>
    void SetTitle(string title);

    /// <summary>Tells the page that a control with a caret has the focus, so the browser's input method and on-screen keyboard serve it.</summary>
    /// <param name="caret">The caret, in the canvas's pixels.</param>
    /// <param name="inputMode">The HTML input mode the keyboard is asked for, or empty for a control whose text is only read, which raises no keyboard.</param>
    void StartTextInput(TextInputArea caret, string inputMode);

    /// <summary>Tells the page where the caret has moved to, which is where an input method shows its candidates.</summary>
    /// <param name="caret">The caret, in the canvas's pixels.</param>
    void MoveTextInput(TextInputArea caret);

    /// <summary>Tells the page that no control takes text any more.</summary>
    void StopTextInput();

    /// <summary>Sets the pointer shape over the canvas.</summary>
    /// <param name="cursor">The CSS cursor.</param>
    void SetCursor(string cursor);

    /// <summary>Makes the canvas fill the screen, or puts it back. A browser only allows it while a person's press or key is handled.</summary>
    /// <param name="on"><see langword="true"/> to fill the screen.</param>
    void SetFullScreen(bool on);

    /// <summary>Gives the canvas the keyboard.</summary>
    void Focus();

    /// <summary>Puts text on the system clipboard. A browser only allows it while a person's press or key is handled.</summary>
    /// <param name="text">The text.</param>
    void SetClipboardText(string text);

    /// <summary>Moves the page's address to a place in the app, adding a step to the browser's history.</summary>
    /// <param name="place">The place, or empty for the app's start.</param>
    void SetPlace(string place);

    /// <summary>Keeps the page open when its person is leaving. Only the answer to the close just asked about is heard.</summary>
    void KeepOpen();

    /// <summary>Takes the files of the drop that has waited longest.</summary>
    /// <returns>The files, or none when no drop waits.</returns>
    BrowserFile[] TakeDroppedFiles();

    /// <summary>Opens the browser's file chooser and reads what the person picks.</summary>
    /// <param name="multiple">Whether more than one file may be picked.</param>
    /// <param name="accept">The file name endings offered, with commas between, or empty for every file.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The files picked, or none when the person cancelled.</returns>
    Task<BrowserFile[]> PickFilesAsync(bool multiple, string accept, CancellationToken cancellationToken);

    /// <summary>Hands a file to the person as a download, which is how a page saves a file.</summary>
    /// <param name="name">The name the file is saved under.</param>
    /// <param name="bytes">The file.</param>
    void Download(string name, ReadOnlySpan<byte> bytes);

    /// <summary>Shows a frame the CPU drew.</summary>
    /// <param name="pixels">The premultiplied BGRA frame.</param>
    /// <param name="size">The frame size in pixels.</param>
    /// <param name="stride">The bytes per line.</param>
    void Present(ReadOnlySpan<byte> pixels, SurfaceSize size, int stride);

    /// <summary>Starts the ARIA mirror of the canvas, which shows a screen reader the window's elements.</summary>
    /// <returns>The mirror, which the caller owns.</returns>
    IAriaPage CreateAriaPage();

    /// <summary>Makes a GPU device of the canvas. A canvas draws one way only, so one that gave a device never draws another way.</summary>
    /// <param name="kind">The GPU interface asked for: <see cref="RenderBackendKind.WebGpu"/> or <see cref="RenderBackendKind.WebGl"/>.</param>
    /// <returns>The device, which the caller owns, or <see langword="null"/> when the browser has no GPU of that kind for the canvas.</returns>
    IQuadDevice? CreateGpuDevice(RenderBackendKind kind);
}
