// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// Loads the frameworks whose classes the Cocoa layer makes objects of, finds those classes, and reads the string constants the frameworks
/// export. The Objective-C runtime only knows a class once its framework is loaded, and nothing else here makes the dynamic loader load
/// QuartzCore or UniformTypeIdentifiers, so they are loaded by path before a class is looked up. A framework stays loaded for the life of
/// the process, so loading one again only finds it.
/// </summary>
[SupportedOSPlatform("macos26.0")]
public static class CocoaFrameworks
{
    /// <summary>The AppKit framework, which also loads Foundation and Core Foundation.</summary>
    private const string AppKit = "/System/Library/Frameworks/AppKit.framework/AppKit";

    /// <summary>The Core Graphics framework, which holds the colour spaces.</summary>
    private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";

    /// <summary>The Foundation framework.</summary>
    private const string Foundation = "/System/Library/Frameworks/Foundation.framework/Foundation";

    /// <summary>The Core Animation framework, which holds <c>CALayer</c> and <c>CAMetalLayer</c>.</summary>
    private const string QuartzCore = "/System/Library/Frameworks/QuartzCore.framework/QuartzCore";

    /// <summary>The framework that holds <c>UTType</c>.</summary>
    private const string UniformTypeIdentifiers = "/System/Library/Frameworks/UniformTypeIdentifiers.framework/UniformTypeIdentifiers";

    /// <summary>Loads AppKit, Core Animation and UniformTypeIdentifiers.</summary>
    /// <exception cref="DllNotFoundException">A framework is missing, as it is on any system but macOS.</exception>
    public static void Load()
    {
        // Core Graphics goes first: Metal's device lookup needs it loaded, which Apple's sample code gets by linking it.
        _ = NativeLibrary.Load(CoreGraphics);
        _ = NativeLibrary.Load(AppKit);
        _ = NativeLibrary.Load(QuartzCore);
        _ = NativeLibrary.Load(UniformTypeIdentifiers);
    }

    /// <summary>Finds a class the loaded frameworks hold.</summary>
    /// <param name="name">The class name in UTF-8 without a terminator.</param>
    /// <returns>The class.</returns>
    /// <exception cref="InvalidOperationException">No loaded framework has the class.</exception>
    public static ObjectiveCClass Class(ReadOnlySpan<byte> name)
    {
        var found = ObjectiveCClass.Lookup(name);
        return found.IsNone ? throw new InvalidOperationException($"No loaded framework has the Objective-C class {System.Text.Encoding.UTF8.GetString(name)}.") : found;
    }

    /// <summary>Reads an object constant Foundation exports, such as <c>NSDefaultRunLoopMode</c>. Foundation owns it, so it is never released.</summary>
    /// <param name="symbol">The constant's name.</param>
    /// <returns>The object.</returns>
    /// <exception cref="InvalidOperationException">Foundation exports no constant of that name.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCObject FoundationConstant(string symbol) => Constant(Foundation, symbol);

    /// <summary>Reads an object constant AppKit exports, such as <c>NSAccessibilityTextAreaRole</c>. AppKit owns it, so it is never released.</summary>
    /// <param name="symbol">The constant's name.</param>
    /// <returns>The object.</returns>
    /// <exception cref="InvalidOperationException">AppKit exports no constant of that name.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCObject AppKitConstant(string symbol) => Constant(AppKit, symbol);

    /// <summary>Reads a constant string of Core Graphics, such as the name of a colour space.</summary>
    /// <param name="symbol">The constant's name.</param>
    /// <returns>The string object.</returns>
    /// <exception cref="InvalidOperationException">Core Graphics exports no such constant.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ObjectiveCObject CoreGraphicsConstant(string symbol) => Constant(CoreGraphics, symbol);

    /// <summary>Reads an object constant a framework exports.</summary>
    /// <param name="library">The framework's path.</param>
    /// <param name="symbol">The constant's name.</param>
    /// <returns>The object.</returns>
    /// <exception cref="InvalidOperationException">The framework exports no constant of that name.</exception>
    private static ObjectiveCObject Constant(string library, string symbol)
    {
        // The export is the address of a global that holds the object's address, so the object is read from it.
        var handle = NativeLibrary.Load(library);
        return NativeLibrary.TryGetExport(handle, symbol, out var address)
            ? new(Marshal.ReadIntPtr(address))
            : throw new InvalidOperationException($"{library} exports no {symbol}.");
    }
}
