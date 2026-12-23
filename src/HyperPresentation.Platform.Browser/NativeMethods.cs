// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices.JavaScript;

namespace HyperPresentation.Platform.Browser;

/// <summary>The functions of <c>Browser.js</c>. Most take the state <see cref="Attach"/> returns.</summary>
internal static partial class NativeMethods
{
    /// <summary>The name the module is imported under.</summary>
    internal const string Module = "hyperpresentation.browser";

    /// <summary>Finds the canvas with an id, or makes one that fills the page.</summary>
    /// <param name="id">The canvas element's id.</param>
    /// <returns>The window's state in the page.</returns>
    [JSImport("attach", Module)]
    internal static partial JSObject Attach(string id);

    /// <summary>Starts the page telling the program that it has something to read.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="turn">Called by the page.</param>
    [JSImport("listen", Module)]
    internal static partial void Listen(JSObject state, [JSMarshalAs<JSType.Function>] Action turn);

    /// <summary>Writes the canvas's width, height and scale.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="destination">Receives the three numbers.</param>
    [JSImport("size", Module)]
    internal static partial void Size(JSObject state, [JSMarshalAs<JSType.MemoryView>] Span<double> destination);

    /// <summary>Writes whether the person prefers dark colours, more contrast and less motion.</summary>
    /// <param name="destination">Receives the three numbers, each 1 or 0.</param>
    [JSImport("preferences", Module)]
    internal static partial void Preferences([JSMarshalAs<JSType.MemoryView>] Span<double> destination);

    /// <summary>Gets the page's language.</summary>
    /// <returns>The language, such as <c>en-AU</c>.</returns>
    [JSImport("locale", Module)]
    internal static partial string Locale();

    /// <summary>Gets whether the page runs on an Apple system.</summary>
    /// <returns><see langword="true"/> on a Mac, an iPhone or an iPad.</returns>
    [JSImport("isApple", Module)]
    internal static partial bool IsApple();

    /// <summary>Takes the events that wait.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="destination">Receives the records.</param>
    /// <returns>The numbers written.</returns>
    [JSImport("readEvents", Module)]
    internal static partial int ReadEvents(JSObject state, [JSMarshalAs<JSType.MemoryView>] Span<double> destination);

    /// <summary>Gets a text an event names.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="index">The text's number.</param>
    /// <returns>The text.</returns>
    [JSImport("textOf", Module)]
    internal static partial string TextOf(JSObject state, int index);

    /// <summary>Lets go of the texts of the events read.</summary>
    /// <param name="state">The window's state.</param>
    [JSImport("releaseTexts", Module)]
    internal static partial void ReleaseTexts(JSObject state);

    /// <summary>Asks for one turn when the display is ready for a frame.</summary>
    /// <param name="state">The window's state.</param>
    [JSImport("requestFrame", Module)]
    internal static partial void RequestFrame(JSObject state);

    /// <summary>Asks for one turn soon.</summary>
    /// <param name="state">The window's state.</param>
    [JSImport("wake", Module)]
    internal static partial void Wake(JSObject state);

    /// <summary>Sets the page's title.</summary>
    /// <param name="title">The title.</param>
    [JSImport("setTitle", Module)]
    internal static partial void SetTitle(string title);

    /// <summary>Puts the page's text box at a caret and gives it the keyboard when the control takes text.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="x">The caret's left edge in the canvas's pixels.</param>
    /// <param name="y">The caret's top edge in the canvas's pixels.</param>
    /// <param name="height">The caret's height in the canvas's pixels.</param>
    /// <param name="inputMode">The HTML input mode, or empty for text that is only read.</param>
    [JSImport("startTextInput", Module)]
    internal static partial void StartTextInput(JSObject state, int x, int y, int height, string inputMode);

    /// <summary>Moves the page's text box to a caret.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="x">The caret's left edge in the canvas's pixels.</param>
    /// <param name="y">The caret's top edge in the canvas's pixels.</param>
    /// <param name="height">The caret's height in the canvas's pixels.</param>
    [JSImport("moveTextInput", Module)]
    internal static partial void MoveTextInput(JSObject state, int x, int y, int height);

    /// <summary>Gives the keyboard back to the canvas.</summary>
    /// <param name="state">The window's state.</param>
    [JSImport("stopTextInput", Module)]
    internal static partial void StopTextInput(JSObject state);

    /// <summary>Sets the pointer shape over the canvas.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="cursor">The CSS cursor.</param>
    [JSImport("setCursor", Module)]
    internal static partial void SetCursor(JSObject state, string cursor);

    /// <summary>Makes the canvas fill the screen, or puts it back.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="on">Whether it fills the screen.</param>
    [JSImport("setFullScreen", Module)]
    internal static partial void SetFullScreen(JSObject state, bool on);

    /// <summary>Gives the canvas the keyboard.</summary>
    /// <param name="state">The window's state.</param>
    [JSImport("focus", Module)]
    internal static partial void Focus(JSObject state);

    /// <summary>Puts text on the system clipboard.</summary>
    /// <param name="text">The text.</param>
    [JSImport("setClipboardText", Module)]
    internal static partial void SetClipboardText(string text);

    /// <summary>Shows a frame the CPU drew.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="stride">The bytes per line.</param>
    /// <param name="pixels">The premultiplied BGRA pixels, which the page only reads.</param>
    [JSImport("present", Module)]
    internal static partial void Present(JSObject state, int width, int height, int stride, [JSMarshalAs<JSType.MemoryView>] Span<byte> pixels);

    /// <summary>Opens the browser's file chooser and reads what the person picks.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="multiple">Whether more than one file may be picked.</param>
    /// <param name="accept">The file name endings offered, or empty.</param>
    /// <returns>A task that gives the number of files picked.</returns>
    [JSImport("pickFiles", Module)]
    internal static partial Task<int> PickFilesAsync(JSObject state, bool multiple, string accept);

    /// <summary>Gets the name of a picked file.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="index">The file's place among those picked.</param>
    /// <returns>The name.</returns>
    [JSImport("pickedName", Module)]
    internal static partial string PickedName(JSObject state, int index);

    /// <summary>Gets the size of a picked file.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="index">The file's place among those picked.</param>
    /// <returns>The size in bytes.</returns>
    [JSImport("pickedSize", Module)]
    internal static partial int PickedSize(JSObject state, int index);

    /// <summary>Copies what is in a picked file.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="index">The file's place among those picked.</param>
    /// <param name="destination">Receives the bytes.</param>
    [JSImport("readPicked", Module)]
    internal static partial void ReadPicked(JSObject state, int index, [JSMarshalAs<JSType.MemoryView>] Span<byte> destination);

    /// <summary>Lets go of the picked files.</summary>
    /// <param name="state">The window's state.</param>
    [JSImport("releasePicked", Module)]
    internal static partial void ReleasePicked(JSObject state);

    /// <summary>Starts the ARIA mirror of the canvas.</summary>
    /// <param name="state">The window's state.</param>
    /// <returns>The mirror's state.</returns>
    [JSImport("ariaAttach", Module)]
    internal static partial JSObject AriaAttach(JSObject state);

    /// <summary>Gives what the page calls when a screen reader uses an element.</summary>
    /// <param name="aria">The mirror's state.</param>
    /// <param name="activated">Called with the element's number.</param>
    [JSImport("ariaListen", Module)]
    internal static partial void AriaListen(JSObject aria, [JSMarshalAs<JSType.Function<JSType.Number>>] Action<int> activated);

    /// <summary>Makes or changes an element of the mirror.</summary>
    /// <param name="aria">The mirror's state.</param>
    /// <param name="id">The element's number.</param>
    /// <param name="role">The ARIA role, or empty.</param>
    /// <param name="label">The label, or empty.</param>
    /// <param name="text">The element's own text, or empty.</param>
    /// <param name="description">The description, or empty.</param>
    /// <param name="attributes">The other attributes, one <c>name=value</c> on each line.</param>
    [JSImport("ariaSet", Module)]
    internal static partial void AriaSet(JSObject aria, int id, string role, string label, string text, string description, string attributes);

    /// <summary>Puts elements inside another, in order.</summary>
    /// <param name="aria">The mirror's state.</param>
    /// <param name="id">The parent's number.</param>
    /// <param name="children">The children's numbers.</param>
    [JSImport("ariaChildren", Module)]
    internal static partial void AriaChildren(JSObject aria, int id, [JSMarshalAs<JSType.MemoryView>] Span<int> children);

    /// <summary>Makes an element the root of the mirror.</summary>
    /// <param name="aria">The mirror's state.</param>
    /// <param name="id">The element's number.</param>
    [JSImport("ariaRoot", Module)]
    internal static partial void AriaRoot(JSObject aria, int id);

    /// <summary>Takes an element out of the mirror.</summary>
    /// <param name="aria">The mirror's state.</param>
    /// <param name="id">The element's number.</param>
    [JSImport("ariaRemove", Module)]
    internal static partial void AriaRemove(JSObject aria, int id);

    /// <summary>Says which element has the keyboard focus.</summary>
    /// <param name="aria">The mirror's state.</param>
    /// <param name="id">The element's number, or -1.</param>
    [JSImport("ariaFocus", Module)]
    internal static partial void AriaFocus(JSObject aria, int id);

    /// <summary>Has the screen reader speak some words.</summary>
    /// <param name="aria">The mirror's state.</param>
    /// <param name="message">The words.</param>
    [JSImport("ariaAnnounce", Module)]
    internal static partial void AriaAnnounce(JSObject aria, string message);

    /// <summary>Takes the mirror out of the page.</summary>
    /// <param name="aria">The mirror's state.</param>
    [JSImport("ariaDetach", Module)]
    internal static partial void AriaDetach(JSObject aria);

    /// <summary>Gets the canvas element.</summary>
    /// <param name="state">The window's state.</param>
    /// <returns>The element.</returns>
    [JSImport("canvasOf", Module)]
    internal static partial JSObject CanvasOf(JSObject state);

    /// <summary>Stops the page telling the program anything, and removes a canvas the window made.</summary>
    /// <param name="state">The window's state.</param>
    [JSImport("detach", Module)]
    internal static partial void Detach(JSObject state);
}
