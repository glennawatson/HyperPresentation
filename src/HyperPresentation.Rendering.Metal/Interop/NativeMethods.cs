// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>
/// The Objective-C calls a frame is drawn with. The macOS bindings make a managed object for each object they return, and a frame
/// gets a new drawable, command buffer and encoder from Metal, so the frame is encoded through these instead and allocates nothing.
/// Everything made once goes through the bindings.
/// </summary>
internal static unsafe partial class NativeMethods
{
    /// <summary>The Objective-C runtime library.</summary>
    private const string ObjectiveC = "/usr/lib/libobjc.A.dylib";

    /// <summary>Native <c>objc_msgSend</c> that returns an object.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The returned object.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint Send(nint receiver, nint selector);

    /// <summary>Native <c>objc_msgSend</c> with an object argument that returns an object.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The returned object.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint Send(nint receiver, nint selector, nint argument);

    /// <summary>Native <c>objc_msgSend</c> with no result.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoid(nint receiver, nint selector);

    /// <summary>Native <c>objc_msgSend</c> with an object argument and no result.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoid(nint receiver, nint selector, nint argument);

    /// <summary>Native <c>objc_msgSend</c> with an object and an index, such as a fragment texture and its slot.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The object argument.</param>
    /// <param name="index">The index.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoidAtIndex(nint receiver, nint selector, nint argument, nuint index);

    /// <summary>Native <c>setVertexBuffer:offset:atIndex:</c>.</summary>
    /// <param name="receiver">The render command encoder.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">The byte offset.</param>
    /// <param name="index">The buffer index.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVertexBuffer(nint receiver, nint selector, nint buffer, nuint offset, nuint index);

    /// <summary>Native <c>setVertexBytes:length:atIndex:</c>.</summary>
    /// <param name="receiver">The render command encoder.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="bytes">The bytes.</param>
    /// <param name="length">The number of bytes.</param>
    /// <param name="index">The buffer index.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVertexBytes(nint receiver, nint selector, void* bytes, nuint length, nuint index);

    /// <summary>Native <c>drawPrimitives:vertexStart:vertexCount:</c>.</summary>
    /// <param name="receiver">The render command encoder.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="primitive">The primitive type.</param>
    /// <param name="start">The first vertex.</param>
    /// <param name="count">The number of vertices.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendDraw(nint receiver, nint selector, nuint primitive, nuint start, nuint count);

    /// <summary>Native <c>setScissorRect:</c>. The bindings' MTLScissorRect cannot be passed by value through a source-generated import, so the rectangle is our own blittable copy of it.</summary>
    /// <param name="receiver">The render command encoder.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="scissor">The rectangle.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendScissor(nint receiver, nint selector, MetalScissor scissor);

    /// <summary>Native <c>objc_autoreleasePoolPush</c>, which costs nothing managed, unlike a new NSAutoreleasePool.</summary>
    /// <returns>The pool.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_autoreleasePoolPush")]
    internal static partial nint AutoreleasePoolPush();

    /// <summary>Native <c>objc_autoreleasePoolPop</c>.</summary>
    /// <param name="pool">The pool.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_autoreleasePoolPop")]
    internal static partial void AutoreleasePoolPop(nint pool);
}
