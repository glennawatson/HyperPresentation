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

    /// <summary>Sends the report to the test that opened the browser.</summary>
    /// <param name="text">The report.</param>
    /// <returns>A task that completes when the report is sent.</returns>
    [JSImport("report", Module)]
    internal static partial Task ReportAsync(string text);
}
