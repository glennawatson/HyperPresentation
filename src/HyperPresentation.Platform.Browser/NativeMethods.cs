// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices.JavaScript;

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// The functions of the page's modules: <c>Browser.js</c> for the window, and one each for saved state, the ARIA mirror, sound
/// and video. Most of the window's take the state <see cref="Attach"/> returns.
/// </summary>
internal static partial class NativeMethods
{
    /// <summary>The name the window's module is imported under.</summary>
    internal const string Module = "hyperpresentation.browser";

    /// <summary>The name the module of saved state is imported under.</summary>
    internal const string StorageModule = "hyperpresentation.browser.storage";

    /// <summary>The name the module of the ARIA mirror is imported under.</summary>
    internal const string AriaModule = "hyperpresentation.browser.aria";

    /// <summary>The name the module of sound is imported under.</summary>
    internal const string SoundModule = "hyperpresentation.browser.sound";

    /// <summary>The name the module of video is imported under.</summary>
    internal const string VideoModule = "hyperpresentation.browser.video";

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

    /// <summary>Hands a file to the person as a download.</summary>
    /// <param name="name">The name the file is saved under.</param>
    /// <param name="bytes">The file.</param>
    [JSImport("download", Module)]
    internal static partial void Download(string name, [JSMarshalAs<JSType.MemoryView>] Span<byte> bytes);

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

    /// <summary>Gets the number of files in the drop that has waited longest.</summary>
    /// <param name="state">The window's state.</param>
    /// <returns>The number of files, or 0 when no drop waits.</returns>
    [JSImport("droppedCount", Module)]
    internal static partial int DroppedCount(JSObject state);

    /// <summary>Gets the name of a dropped file.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="index">The file's place in the drop.</param>
    /// <returns>The name.</returns>
    [JSImport("droppedName", Module)]
    internal static partial string DroppedName(JSObject state, int index);

    /// <summary>Gets the size of a dropped file.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="index">The file's place in the drop.</param>
    /// <returns>The size in bytes.</returns>
    [JSImport("droppedSize", Module)]
    internal static partial int DroppedSize(JSObject state, int index);

    /// <summary>Reads a dropped file.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="index">The file's place in the drop.</param>
    /// <param name="destination">Receives the file.</param>
    [JSImport("readDropped", Module)]
    internal static partial void ReadDropped(JSObject state, int index, [JSMarshalAs<JSType.MemoryView>] Span<byte> destination);

    /// <summary>Lets go of the drop that has waited longest.</summary>
    /// <param name="state">The window's state.</param>
    [JSImport("releaseDropped", Module)]
    internal static partial void ReleaseDropped(JSObject state);

    /// <summary>Keeps the page open when its person is leaving, so the browser asks them whether to leave.</summary>
    /// <param name="state">The window's state.</param>
    [JSImport("keepOpen", Module)]
    internal static partial void KeepOpen(JSObject state);

    /// <summary>Gets the place in the app the page's address names.</summary>
    /// <param name="state">The window's state.</param>
    /// <returns>The place, or empty.</returns>
    [JSImport("place", Module)]
    internal static partial string Place(JSObject state);

    /// <summary>Moves the page's address to a place in the app, adding a step to the browser's history.</summary>
    /// <param name="state">The window's state.</param>
    /// <param name="place">The place.</param>
    [JSImport("setPlace", Module)]
    internal static partial void SetPlace(JSObject state, string place);

    /// <summary>Starts the ARIA mirror of the canvas.</summary>
    /// <param name="state">The window's state.</param>
    /// <returns>The mirror's state.</returns>
    [JSImport("ariaAttach", AriaModule)]
    internal static partial JSObject AriaAttach(JSObject state);

    /// <summary>Gives what the page calls when a screen reader uses an element.</summary>
    /// <param name="aria">The mirror's state.</param>
    /// <param name="activated">Called with the element's number.</param>
    [JSImport("ariaListen", AriaModule)]
    internal static partial void AriaListen(JSObject aria, [JSMarshalAs<JSType.Function<JSType.Number>>] Action<int> activated);

    /// <summary>Makes or changes an element of the mirror.</summary>
    /// <param name="aria">The mirror's state.</param>
    /// <param name="id">The element's number.</param>
    /// <param name="role">The ARIA role, or empty.</param>
    /// <param name="label">The label, or empty.</param>
    /// <param name="text">The element's own text, or empty.</param>
    /// <param name="description">The description, or empty.</param>
    /// <param name="attributes">The other attributes, one <c>name=value</c> on each line.</param>
    [JSImport("ariaSet", AriaModule)]
    internal static partial void AriaSet(JSObject aria, int id, string role, string label, string text, string description, string attributes);

    /// <summary>Puts elements inside another, in order.</summary>
    /// <param name="aria">The mirror's state.</param>
    /// <param name="id">The parent's number.</param>
    /// <param name="children">The children's numbers.</param>
    [JSImport("ariaChildren", AriaModule)]
    internal static partial void AriaChildren(JSObject aria, int id, [JSMarshalAs<JSType.MemoryView>] Span<int> children);

    /// <summary>Makes an element the root of the mirror.</summary>
    /// <param name="aria">The mirror's state.</param>
    /// <param name="id">The element's number.</param>
    [JSImport("ariaRoot", AriaModule)]
    internal static partial void AriaRoot(JSObject aria, int id);

    /// <summary>Takes an element out of the mirror.</summary>
    /// <param name="aria">The mirror's state.</param>
    /// <param name="id">The element's number.</param>
    [JSImport("ariaRemove", AriaModule)]
    internal static partial void AriaRemove(JSObject aria, int id);

    /// <summary>Says which element has the keyboard focus.</summary>
    /// <param name="aria">The mirror's state.</param>
    /// <param name="id">The element's number, or -1.</param>
    [JSImport("ariaFocus", AriaModule)]
    internal static partial void AriaFocus(JSObject aria, int id);

    /// <summary>Has the screen reader speak some words.</summary>
    /// <param name="aria">The mirror's state.</param>
    /// <param name="message">The words.</param>
    [JSImport("ariaAnnounce", AriaModule)]
    internal static partial void AriaAnnounce(JSObject aria, string message);

    /// <summary>Takes the mirror out of the page.</summary>
    /// <param name="aria">The mirror's state.</param>
    [JSImport("ariaDetach", AriaModule)]
    internal static partial void AriaDetach(JSObject aria);

    /// <summary>Gets a value indicating whether the browser plays sound.</summary>
    /// <returns><see langword="true"/> when it does.</returns>
    [JSImport("soundAvailable", SoundModule)]
    internal static partial bool SoundAvailable();

    /// <summary>Makes the state of a stream of sound, which plays nothing until it is started.</summary>
    /// <returns>The stream's state in the page.</returns>
    [JSImport("soundOpen", SoundModule)]
    internal static partial JSObject SoundOpen();

    /// <summary>Opens a stream of sound.</summary>
    /// <param name="sound">The stream's state.</param>
    /// <param name="sampleRate">The samples each second for each channel.</param>
    /// <param name="channels">The number of channels.</param>
    /// <returns><see langword="true"/> when the stream is open.</returns>
    [JSImport("soundStart", SoundModule)]
    internal static partial bool SoundStart(JSObject sound, int sampleRate, int channels);

    /// <summary>Waits until a stream's device is awake, or until a browser that holds sound back has been given long enough.</summary>
    /// <param name="sound">The stream's state.</param>
    /// <returns>A task that completes when sound can be given.</returns>
    [JSImport("soundReady", SoundModule)]
    internal static partial Task SoundReadyAsync(JSObject sound);

    /// <summary>Gives a stream sound to play after what it already has.</summary>
    /// <param name="sound">The stream's state.</param>
    /// <param name="samples">The bytes of interleaved 32-bit float samples.</param>
    [JSImport("soundWrite", SoundModule)]
    internal static partial void SoundWrite(JSObject sound, [JSMarshalAs<JSType.MemoryView>] Span<byte> samples);

    /// <summary>Gets the seconds of written sound that have not been heard yet.</summary>
    /// <param name="sound">The stream's state.</param>
    /// <returns>The seconds.</returns>
    [JSImport("soundQueued", SoundModule)]
    internal static partial double SoundQueued(JSObject sound);

    /// <summary>Gets the seconds the browser and the device take to make a sound heard once its turn comes.</summary>
    /// <param name="sound">The stream's state.</param>
    /// <returns>The seconds.</returns>
    [JSImport("soundDelay", SoundModule)]
    internal static partial double SoundDelay(JSObject sound);

    /// <summary>Throws away the sound of a stream that has not been heard yet.</summary>
    /// <param name="sound">The stream's state.</param>
    [JSImport("soundFlush", SoundModule)]
    internal static partial void SoundFlush(JSObject sound);

    /// <summary>Closes a stream of sound.</summary>
    /// <param name="sound">The stream's state.</param>
    [JSImport("soundClose", SoundModule)]
    internal static partial void SoundClose(JSObject sound);

    /// <summary>Gets the canvas element.</summary>
    /// <param name="state">The window's state.</param>
    /// <returns>The element.</returns>
    [JSImport("canvasOf", Module)]
    internal static partial JSObject CanvasOf(JSObject state);

    /// <summary>Opens the origin's private file system and reads every kept file.</summary>
    /// <returns>A task that gives the storage's state in the page.</returns>
    [JSImport("storageOpen", StorageModule)]
    internal static partial Task<JSObject> StorageOpenAsync();

    /// <summary>Gets a value indicating whether the browser gave the page a file system to keep files in.</summary>
    /// <param name="storage">The storage's state.</param>
    /// <returns><see langword="true"/> when files are kept.</returns>
    [JSImport("storageKeeps", StorageModule)]
    internal static partial bool StorageKeeps(JSObject storage);

    /// <summary>Gets the number of kept files that were read as the storage opened.</summary>
    /// <param name="storage">The storage's state.</param>
    /// <returns>The number of files.</returns>
    [JSImport("storageCount", StorageModule)]
    internal static partial int StorageCount(JSObject storage);

    /// <summary>Gets the name of a kept file: its path under the storage's root, with forward slashes.</summary>
    /// <param name="storage">The storage's state.</param>
    /// <param name="index">The file's place.</param>
    /// <returns>The name.</returns>
    [JSImport("storageName", StorageModule)]
    internal static partial string StorageName(JSObject storage, int index);

    /// <summary>Gets the size of a kept file.</summary>
    /// <param name="storage">The storage's state.</param>
    /// <param name="index">The file's place.</param>
    /// <returns>The size in bytes.</returns>
    [JSImport("storageSize", StorageModule)]
    internal static partial int StorageSize(JSObject storage, int index);

    /// <summary>Copies what is in a kept file.</summary>
    /// <param name="storage">The storage's state.</param>
    /// <param name="index">The file's place.</param>
    /// <param name="destination">Receives the bytes.</param>
    [JSImport("storageRead", StorageModule)]
    internal static partial void StorageRead(JSObject storage, int index, [JSMarshalAs<JSType.MemoryView>] Span<byte> destination);

    /// <summary>Lets go of the kept files that were read as the storage opened.</summary>
    /// <param name="storage">The storage's state.</param>
    [JSImport("storageRelease", StorageModule)]
    internal static partial void StorageRelease(JSObject storage);

    /// <summary>Keeps a file. The page copies the bytes and writes them after what it was already asked to write.</summary>
    /// <param name="storage">The storage's state.</param>
    /// <param name="path">The file's name.</param>
    /// <param name="bytes">What is in the file.</param>
    [JSImport("storageWrite", StorageModule)]
    internal static partial void StorageWrite(JSObject storage, string path, [JSMarshalAs<JSType.MemoryView>] Span<byte> bytes);

    /// <summary>Stops keeping a file.</summary>
    /// <param name="storage">The storage's state.</param>
    /// <param name="path">The file's name.</param>
    [JSImport("storageDelete", StorageModule)]
    internal static partial void StorageDelete(JSObject storage, string path);

    /// <summary>Waits for every write and delete asked for so far.</summary>
    /// <param name="storage">The storage's state.</param>
    /// <returns>A task that gives the number that failed.</returns>
    [JSImport("storageSettled", StorageModule)]
    internal static partial Task<int> StorageSettledAsync(JSObject storage);

    /// <summary>Has the page call the program when its files may have changed.</summary>
    /// <param name="storage">The storage's state.</param>
    /// <param name="changed">What the page calls.</param>
    [JSImport("storageWatch", StorageModule)]
    internal static partial void StorageWatch(JSObject storage, [JSMarshalAs<JSType.Function>] Action changed);

    /// <summary>Has the page call the program now, as it does when the page is hidden.</summary>
    /// <param name="storage">The storage's state.</param>
    [JSImport("storageAsk", StorageModule)]
    internal static partial void StorageAsk(JSObject storage);

    /// <summary>Asks whether the browser has a video decoder a page can give packets to.</summary>
    /// <returns><see langword="true"/> when it has one.</returns>
    [JSImport("videoAvailable", VideoModule)]
    internal static partial bool VideoAvailable();

    /// <summary>Makes a decoder for one video, which starts asking the browser whether it can decode it.</summary>
    /// <param name="codec">The codec, as the browser names it.</param>
    /// <param name="width">The width of the pictures.</param>
    /// <param name="height">The height of the pictures.</param>
    /// <param name="description">What the codec needs before its first packet, or empty.</param>
    /// <returns>The decoder's state in the page.</returns>
    [JSImport("videoOpen", VideoModule)]
    internal static partial JSObject VideoOpen(string codec, int width, int height, [JSMarshalAs<JSType.MemoryView>] Span<byte> description);

    /// <summary>Waits for the browser to say whether it can decode the video.</summary>
    /// <param name="video">The decoder's state.</param>
    /// <returns>A task that gives the answer.</returns>
    [JSImport("videoSupported", VideoModule)]
    internal static partial Task<bool> VideoSupportedAsync(JSObject video);

    /// <summary>Gives the decoder a packet.</summary>
    /// <param name="video">The decoder's state.</param>
    /// <param name="data">The packet.</param>
    /// <param name="time">When its picture is shown, in seconds.</param>
    /// <param name="isKey">Whether the picture needs no other picture.</param>
    [JSImport("videoDecode", VideoModule)]
    internal static partial void VideoDecode(JSObject video, [JSMarshalAs<JSType.MemoryView>] Span<byte> data, double time, bool isKey);

    /// <summary>Gets the number of packets given whose pictures have not arrived.</summary>
    /// <param name="video">The decoder's state.</param>
    /// <returns>The number.</returns>
    [JSImport("videoOnTheWay", VideoModule)]
    internal static partial int VideoOnTheWay(JSObject video);

    /// <summary>Gets why the decoder failed.</summary>
    /// <param name="video">The decoder's state.</param>
    /// <returns>The reason, or empty when it has not failed.</returns>
    [JSImport("videoFailure", VideoModule)]
    internal static partial string VideoFailure(JSObject video);

    /// <summary>Takes the next picture that arrived.</summary>
    /// <param name="video">The decoder's state.</param>
    /// <param name="destination">Receives four numbers: the picture's id, width, height and time in seconds.</param>
    /// <returns><see langword="true"/> when there was one.</returns>
    [JSImport("videoNext", VideoModule)]
    internal static partial bool VideoNext(JSObject video, [JSMarshalAs<JSType.MemoryView>] Span<double> destination);

    /// <summary>Copies a picture's pixels and lets the page forget them.</summary>
    /// <param name="video">The decoder's state.</param>
    /// <param name="id">The picture's id.</param>
    /// <param name="destination">Receives the pixels.</param>
    [JSImport("videoCopy", VideoModule)]
    internal static partial void VideoCopy(JSObject video, int id, [JSMarshalAs<JSType.MemoryView>] Span<byte> destination);

    /// <summary>Lets the page forget a picture that is not shown.</summary>
    /// <param name="video">The decoder's state.</param>
    /// <param name="id">The picture's id.</param>
    [JSImport("videoDrop", VideoModule)]
    internal static partial void VideoDrop(JSObject video, int id);

    /// <summary>Waits until a picture has arrived, none is on its way, or the decoder has failed.</summary>
    /// <param name="video">The decoder's state.</param>
    /// <returns>A task that completes then.</returns>
    [JSImport("videoWait", VideoModule)]
    internal static partial Task VideoWaitAsync(JSObject video);

    /// <summary>Waits until every picture on its way has arrived.</summary>
    /// <param name="video">The decoder's state.</param>
    /// <returns>A task that completes then.</returns>
    [JSImport("videoFinish", VideoModule)]
    internal static partial Task VideoFinishAsync(JSObject video);

    /// <summary>Makes the decoder forget what it was given and what arrived.</summary>
    /// <param name="video">The decoder's state.</param>
    [JSImport("videoReset", VideoModule)]
    internal static partial void VideoReset(JSObject video);

    /// <summary>Closes the decoder.</summary>
    /// <param name="video">The decoder's state.</param>
    [JSImport("videoClose", VideoModule)]
    internal static partial void VideoClose(JSObject video);

    /// <summary>Stops the page telling the program anything, and removes a canvas the window made.</summary>
    /// <param name="state">The window's state.</param>
    [JSImport("detach", Module)]
    internal static partial void Detach(JSObject state);
}
