// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices.JavaScript;

namespace HyperPresentation.BrowserRun;

/// <summary>The functions of <c>run.js</c>: what the checks ask of the page.</summary>
internal static partial class PageMethods
{
    /// <summary>The name the module is imported under.</summary>
    internal const string Module = "hyperpresentation.run";

    /// <summary>Adds a canvas to the page.</summary>
    /// <param name="id">The canvas's id.</param>
    /// <param name="width">The width in CSS pixels.</param>
    /// <param name="height">The height in CSS pixels.</param>
    [JSImport("addCanvas", Module)]
    internal static partial void AddCanvas(string id, int width, int height);

    /// <summary>Reads one pixel of a canvas drawn with its 2D context.</summary>
    /// <param name="id">The canvas's id.</param>
    /// <param name="x">The pixel's x.</param>
    /// <param name="y">The pixel's y.</param>
    /// <returns>The pixel as 0xRRGGBBAA.</returns>
    [JSImport("pixelOf", Module)]
    internal static partial int PixelOf(string id, int x, int y);

    /// <summary>Presses and lets go of the main button.</summary>
    /// <param name="id">The canvas's id.</param>
    /// <param name="x">The x in the canvas's pixels.</param>
    /// <param name="y">The y in the canvas's pixels.</param>
    [JSImport("click", Module)]
    internal static partial void Click(string id, int x, int y);

    /// <summary>Counts the elements inside a canvas that a selector finds, which are the ones a screen reader is shown.</summary>
    /// <param name="id">The canvas's id.</param>
    /// <param name="selector">The CSS selector.</param>
    /// <returns>The number of elements.</returns>
    [JSImport("countInside", Module)]
    internal static partial int CountInside(string id, string selector);

    /// <summary>Uses the first element inside a canvas that a selector finds, as a screen reader does.</summary>
    /// <param name="id">The canvas's id.</param>
    /// <param name="selector">The CSS selector.</param>
    /// <returns><see langword="true"/> when there was an element to use.</returns>
    [JSImport("useInside", Module)]
    internal static partial bool UseInside(string id, string selector);

    /// <summary>Reads an attribute of a canvas.</summary>
    /// <param name="id">The canvas's id.</param>
    /// <param name="name">The attribute's name.</param>
    /// <returns>The attribute's value, or empty when the canvas has none.</returns>
    [JSImport("attributeOf", Module)]
    internal static partial string AttributeOf(string id, string name);

    /// <summary>Asks the browser for a WebGL 2 context on a canvas of its own.</summary>
    /// <returns>Empty when the browser gives one, and otherwise why it does not.</returns>
    [JSImport("webGlRefusal", Module)]
    internal static partial string WebGlRefusal();

    /// <summary>Gets the id of the element that has the keyboard.</summary>
    /// <returns>The id, or empty when no element has the keyboard.</returns>
    [JSImport("keyboardOwner", Module)]
    internal static partial string KeyboardOwner();

    /// <summary>Builds text and commits it in a canvas's text box, as an input method does.</summary>
    /// <param name="id">The canvas's id.</param>
    /// <param name="building">The text while it is built.</param>
    /// <param name="committed">The text the input method settles on.</param>
    [JSImport("compose", Module)]
    internal static partial void Compose(string id, string building, string committed);

    /// <summary>Takes a canvas's WebGL context away and gives it back, as a browser does when the GPU resets.</summary>
    /// <param name="id">The canvas's id.</param>
    /// <returns><see langword="true"/> when the browser can do so.</returns>
    [JSImport("loseAndRestoreWebGl", Module)]
    internal static partial bool LoseAndRestoreWebGl(string id);

    /// <summary>Presses and lets go of a key.</summary>
    /// <param name="id">The canvas's id.</param>
    /// <param name="key">The page's name for the key.</param>
    [JSImport("pressKey", Module)]
    internal static partial void PressKey(string id, string key);

    /// <summary>Tells a canvas of one finger going down, moving or lifting.</summary>
    /// <param name="id">The canvas's id.</param>
    /// <param name="type">The pointer event: pointerdown, pointermove or pointerup.</param>
    /// <param name="finger">The finger's number, which is 1 for the first down.</param>
    /// <param name="x">The x in the canvas's pixels.</param>
    /// <param name="y">The y in the canvas's pixels.</param>
    [JSImport("touch", Module)]
    internal static partial void Touch(string id, string type, int finger, int x, int y);

    /// <summary>Turns the wheel.</summary>
    /// <param name="id">The canvas's id.</param>
    /// <param name="deltaY">The pixels scrolled down.</param>
    [JSImport("turnWheel", Module)]
    internal static partial void TurnWheel(string id, int deltaY);

    /// <summary>Pastes text.</summary>
    /// <param name="id">The canvas's id.</param>
    /// <param name="text">The text.</param>
    [JSImport("paste", Module)]
    internal static partial void Paste(string id, string text);

    /// <summary>Drags a file over a canvas and drops it.</summary>
    /// <param name="id">The canvas's id.</param>
    /// <param name="name">The file's name.</param>
    /// <param name="text">What the file holds.</param>
    /// <param name="x">Where it is dropped, across, in page pixels from the canvas's left.</param>
    /// <param name="y">Where it is dropped, down, in page pixels from the canvas's top.</param>
    /// <returns>Whether the canvas took the drag over.</returns>
    [JSImport("dropFile", Module)]
    internal static partial bool DropFile(string id, string name, string text, int x, int y);

    /// <summary>Tells the page its person is leaving.</summary>
    /// <returns>Whether the page asked the browser to stop them.</returns>
    [JSImport("leave", Module)]
    internal static partial bool Leave();

    /// <summary>Moves the page's address as a link does.</summary>
    /// <param name="place">The part after the address's #.</param>
    [JSImport("goTo", Module)]
    internal static partial void GoTo(string place);

    /// <summary>Goes back one step in the browser's history.</summary>
    [JSImport("goBack", Module)]
    internal static partial void GoBack();

    /// <summary>Gets the part of the page's address from its #.</summary>
    /// <returns>The part, or empty.</returns>
    [JSImport("addressPlace", Module)]
    internal static partial string AddressPlace();

    /// <summary>Tells the test that opened the browser that a check is starting. It does not wait for the test to hear.</summary>
    /// <param name="check">The check's name.</param>
    [JSImport("progress", Module)]
    internal static partial void Progress(string check);

    /// <summary>Encodes a short VP8 video with the browser's own encoder: pictures of one colour each, red and blue by turns.</summary>
    /// <param name="width">The width of the pictures.</param>
    /// <param name="height">The height of the pictures.</param>
    /// <param name="frames">The number of pictures.</param>
    /// <returns>A task that gives the number of packets, or -1 in a browser that cannot encode VP8.</returns>
    [JSImport("encodeVideo", Module)]
    internal static partial Task<int> EncodeVideoAsync(int width, int height, int frames);

    /// <summary>Gets the size of an encoded packet.</summary>
    /// <param name="index">The packet's place in the video.</param>
    /// <returns>The size in bytes.</returns>
    [JSImport("encodedSize", Module)]
    internal static partial int EncodedSize(int index);

    /// <summary>Gets when an encoded packet's picture is shown.</summary>
    /// <param name="index">The packet's place in the video.</param>
    /// <returns>The time in seconds.</returns>
    [JSImport("encodedTime", Module)]
    internal static partial double EncodedTime(int index);

    /// <summary>Says whether an encoded packet's picture needs no other picture.</summary>
    /// <param name="index">The packet's place in the video.</param>
    /// <returns>Whether it is a key picture.</returns>
    [JSImport("encodedIsKey", Module)]
    internal static partial bool EncodedIsKey(int index);

    /// <summary>Copies an encoded packet.</summary>
    /// <param name="index">The packet's place in the video.</param>
    /// <param name="destination">Receives the packet.</param>
    [JSImport("readEncoded", Module)]
    internal static partial void ReadEncoded(int index, [JSMarshalAs<JSType.MemoryView>] Span<byte> destination);

    /// <summary>Asks the page's server for a file.</summary>
    /// <param name="path">The file's path from the page.</param>
    /// <param name="count">How many of its first bytes to give.</param>
    /// <returns>The status of the answer, a space and the bytes in hexadecimal.</returns>
    [JSImport("fetchStart", Module)]
    internal static partial Task<string> FetchStartAsync(string path, int count);

    /// <summary>Asks the page's server for a file of text.</summary>
    /// <param name="path">The file's path from the page.</param>
    /// <returns>The text.</returns>
    [JSImport("fetchText", Module)]
    internal static partial Task<string> FetchTextAsync(string path);

    /// <summary>Gets the address the page's head names for a kind of link.</summary>
    /// <param name="relation">The kind of link, such as manifest or icon.</param>
    /// <returns>The address, or empty when the page names none.</returns>
    [JSImport("linkedAddress", Module)]
    internal static partial string LinkedAddress(string relation);

    /// <summary>Checks when the sound module releases a write as a device wakes.</summary>
    /// <param name="address">The address of the embedded sound module.</param>
    /// <returns>Whether the module waited for the device to run.</returns>
    [JSImport("waitsForRunningSound", Module)]
    internal static partial Task<bool> WaitsForRunningSoundAsync(string address);

    /// <summary>Starts noting each piece of sound the program schedules on the browser's sound.</summary>
    [JSImport("watchSound", Module)]
    internal static partial void WatchSound();

    /// <summary>Gets what was noted of the scheduled sound.</summary>
    /// <returns>The frames, the pieces, the sample rate, the channels and the most seconds of sound that waited on the device, with spaces between.</returns>
    [JSImport("soundSeen", Module)]
    internal static partial string SoundSeen();

    /// <summary>Asks whether the browser lets this page make sound now, and not only once a person has used the page.</summary>
    /// <param name="milliseconds">The longest to wait for the device to start.</param>
    /// <returns>A task that gives whether it does.</returns>
    [JSImport("soundAwake", Module)]
    internal static partial Task<bool> SoundAwakeAsync(double milliseconds);

    /// <summary>Asks the test that opened the browser to make a person's input, which a page cannot make itself.</summary>
    /// <param name="command">The command and its values on the first line, and its text on the lines after.</param>
    /// <returns>The status of the answer, a line break and what the input gave.</returns>
    [JSImport("realInput", Module)]
    internal static partial Task<string> RealInputAsync(string command);

    /// <summary>Finds where a place in a canvas's own pixels is on the page.</summary>
    /// <param name="id">The canvas's id.</param>
    /// <param name="x">The x in the canvas's pixels.</param>
    /// <param name="y">The y in the canvas's pixels.</param>
    /// <returns>The place on the page as "x y".</returns>
    [JSImport("pagePointOf", Module)]
    internal static partial string PagePointOf(string id, int x, int y);

    /// <summary>Starts the app's worker, loads a file through it, and asks for the file again with the network down.</summary>
    /// <param name="path">The file to load and ask for again.</param>
    /// <param name="neverLoaded">A file the worker has no copy of, which must fail with the network down.</param>
    /// <returns>"kept" when the worker's copy came back as the file was, and otherwise what went wrong.</returns>
    [JSImport("keptWithoutNetwork", Module)]
    internal static partial Task<string> KeptWithoutNetworkAsync(string path, string neverLoaded);

    /// <summary>Starts recording the files the program hands to the person, and keeps them off the machine that runs the tests.</summary>
    [JSImport("watchDownloads", Module)]
    internal static partial void WatchDownloads();

    /// <summary>Reads the last file the program handed to the person.</summary>
    /// <returns>The file's name, a space and its bytes in hexadecimal, or empty when none was handed over.</returns>
    [JSImport("lastDownload", Module)]
    internal static partial Task<string> LastDownloadAsync();

    /// <summary>Sends the report to the test that opened the browser.</summary>
    /// <param name="text">The report.</param>
    /// <returns>A task that completes when the report is sent.</returns>
    [JSImport("report", Module)]
    internal static partial Task ReportAsync(string text);
}
