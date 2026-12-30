// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices.JavaScript;

namespace HyperPresentation.Benchmarks;

/// <summary>The functions of the benchmark page's own module: what the harness asks of the page, and calls that do nothing, so the cost of a call itself is measured.</summary>
internal static partial class PageMethods
{
    /// <summary>The name the module is imported under.</summary>
    internal const string Module = "hyperpresentation.benchmarks";

    /// <summary>Gets a value of the page's address, such as the benchmarks to run.</summary>
    /// <param name="name">The value's name.</param>
    /// <returns>The value, or empty when the address has none.</returns>
    [JSImport("query", Module)]
    internal static partial string Query(string name);

    /// <summary>Sends text to the tool that opened the browser.</summary>
    /// <param name="path">What the text is: a result, the memory, or the end of the run.</param>
    /// <param name="text">The text.</param>
    /// <returns>A task that completes when the tool has it.</returns>
    [JSImport("send", Module)]
    internal static partial Task SendAsync(string path, string text);

    /// <summary>Adds a canvas to the page.</summary>
    /// <param name="id">The canvas element's id.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    [JSImport("addCanvas", Module)]
    internal static partial void AddCanvas(string id, int width, int height);

    /// <summary>Takes a canvas out of the page.</summary>
    /// <param name="id">The canvas element's id.</param>
    [JSImport("removeCanvas", Module)]
    internal static partial void RemoveCanvas(string id);

    /// <summary>Gets what the page knows of itself: the browser, the bytes of its script heap and the bytes of the program's memory, as JSON.</summary>
    /// <returns>The JSON.</returns>
    [JSImport("pageFacts", Module)]
    internal static partial string PageFacts();

    /// <summary>Does nothing, so only the call is measured.</summary>
    [JSImport("nothing", Module)]
    internal static partial void Nothing();

    /// <summary>Gives a number back, so a call with a number each way is measured.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The same number.</returns>
    [JSImport("echo", Module)]
    internal static partial double Echo(double value);

    /// <summary>Gives the length of a text, so the cost of handing the page a string is measured.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Its length.</returns>
    [JSImport("lengthOf", Module)]
    internal static partial int LengthOf(string text);

    /// <summary>Takes a view of memory and reads nothing of it, so only the handing over is measured.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The number of bytes in the view.</returns>
    [JSImport("viewLength", Module)]
    internal static partial int ViewLength([JSMarshalAs<JSType.MemoryView>] Span<byte> bytes);

    /// <summary>Takes a view of memory and copies it, as a page does with pixels and samples it keeps.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The number of bytes copied.</returns>
    [JSImport("viewCopy", Module)]
    internal static partial int ViewCopy([JSMarshalAs<JSType.MemoryView>] Span<byte> bytes);
}
