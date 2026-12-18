// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>The Objective-C runtime, Core Foundation and Metal functions this library calls, and <c>objc_msgSend</c> once for each shape of message it sends.</summary>
/// <remarks>
/// <para>
/// Every message import is <c>objc_msgSend</c> declared with the exact parameters and result of the method it calls. Apple's
/// <c>objc/message.h</c> says the messaging functions "must be cast to an appropriate function pointer type before being called", and a
/// source-generated import with a fixed signature is that cast: the generator emits a plain <c>DllImport</c> for these blittable
/// signatures, so the call is a direct, non variadic C call and arm64 passes the arguments in the registers the method reads. No call
/// here returns a structure; the 32 and 48 byte structures go in as arguments, which are passed by the C rules.
/// </para>
/// <para>
/// The library path is <c>/usr/lib/libobjc.A.dylib</c>, the versioned name of the runtime. <c>BOOL</c> is one byte and is passed as
/// <see cref="byte"/>; <c>NSUInteger</c> and <c>NSInteger</c> are <see cref="nuint"/> and <see cref="nint"/>.
/// </para>
/// Internal: these are the raw native entry points, which take any address as an object and a selector and so can corrupt native memory
/// when misused. <see cref="ObjectiveCMessages"/>, <see cref="ObjectiveCReference"/>, <see cref="ObjectiveCClass"/> and <c>MetalDevice</c>
/// are the public types above them.</remarks>
internal static partial class NativeMethods
{
    /// <summary>The Objective-C runtime library.</summary>
    internal const string ObjectiveC = "/usr/lib/libobjc.A.dylib";

    /// <summary>The Core Foundation framework.</summary>
    internal const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

    /// <summary>The Metal framework.</summary>
    internal const string Metal = "/System/Library/Frameworks/Metal.framework/Metal";

    /// <summary>Native <c>objc_getClass</c>.</summary>
    /// <param name="name">The class name as a C string.</param>
    /// <returns>The class, or 0 when no class of that name is loaded.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_getClass")]
    internal static partial nint GetClass(ReadOnlySpan<byte> name);

    /// <summary>Native <c>sel_registerName</c>.</summary>
    /// <param name="name">The selector name as a C string.</param>
    /// <returns>The selector.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "sel_registerName")]
    internal static partial nint RegisterSelector(ReadOnlySpan<byte> name);

    /// <summary>Native <c>objc_retain</c>, the call ARC code makes to take a hold.</summary>
    /// <param name="value">The object, or 0.</param>
    /// <returns>The same object.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_retain")]
    internal static partial nint Retain(nint value);

    /// <summary>Native <c>objc_release</c>, the call ARC code makes to give a hold back.</summary>
    /// <param name="value">The object, or 0.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_release")]
    internal static partial void Release(nint value);

    /// <summary>Native <c>objc_autoreleasePoolPush</c>, which costs nothing managed, unlike a new NSAutoreleasePool.</summary>
    /// <returns>The pool.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_autoreleasePoolPush")]
    internal static partial nint AutoreleasePoolPush();

    /// <summary>Native <c>objc_autoreleasePoolPop</c>.</summary>
    /// <param name="pool">The pool.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_autoreleasePoolPop")]
    internal static partial void AutoreleasePoolPop(nint pool);

    /// <summary>Native <c>objc_allocateClassPair</c>.</summary>
    /// <param name="superclass">The class the new one derives from.</param>
    /// <param name="name">The new class's name as a C string.</param>
    /// <param name="extraBytes">The bytes to add after each instance, usually 0.</param>
    /// <returns>The new class, or 0 when the name is taken.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_allocateClassPair")]
    internal static partial nint AllocateClassPair(nint superclass, ReadOnlySpan<byte> name, nuint extraBytes);

    /// <summary>Native <c>objc_registerClassPair</c>.</summary>
    /// <param name="type">The class made by <see cref="AllocateClassPair"/>.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_registerClassPair")]
    internal static partial void RegisterClassPair(nint type);

    /// <summary>Native <c>class_addMethod</c>.</summary>
    /// <param name="type">The class.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="implementation">The address of the function, which takes the object and the selector first.</param>
    /// <param name="types">The type encoding as a C string.</param>
    /// <returns>1 when added, 0 when the class already has the method.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "class_addMethod")]
    internal static partial byte AddMethod(nint type, nint selector, nint implementation, ReadOnlySpan<byte> types);

    /// <summary>Native <c>class_addIvar</c>.</summary>
    /// <param name="type">The class, before it is registered.</param>
    /// <param name="name">The field name as a C string.</param>
    /// <param name="size">The field size in bytes.</param>
    /// <param name="alignment">The base 2 logarithm of the field's alignment.</param>
    /// <param name="types">The type encoding as a C string.</param>
    /// <returns>1 when added.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "class_addIvar")]
    internal static partial byte AddField(nint type, ReadOnlySpan<byte> name, nuint size, byte alignment, ReadOnlySpan<byte> types);

    /// <summary>Native <c>class_getInstanceVariable</c>.</summary>
    /// <param name="type">The class.</param>
    /// <param name="name">The field name as a C string.</param>
    /// <returns>The field, or 0 when the class has none of that name.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "class_getInstanceVariable")]
    internal static partial nint GetField(nint type, ReadOnlySpan<byte> name);

    /// <summary>Native <c>ivar_getOffset</c>.</summary>
    /// <param name="field">The field.</param>
    /// <returns>Its byte offset from the start of an instance.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "ivar_getOffset")]
    internal static partial nint FieldOffset(nint field);

    /// <summary>Native <c>CFStringCreateWithCharacters</c>, whose result is toll-free bridged to <c>NSString</c>.</summary>
    /// <param name="allocator">The allocator, or 0 for the default.</param>
    /// <param name="characters">The UTF-16 code units.</param>
    /// <param name="length">The number of code units.</param>
    /// <returns>The string, which the caller owns, or 0 on failure.</returns>
    [LibraryImport(CoreFoundation, EntryPoint = "CFStringCreateWithCharacters")]
    internal static partial nint StringCreate(nint allocator, ReadOnlySpan<ushort> characters, nint length);

    /// <summary>Native <c>CFStringGetLength</c>.</summary>
    /// <param name="text">The string.</param>
    /// <returns>Its length in UTF-16 code units.</returns>
    [LibraryImport(CoreFoundation, EntryPoint = "CFStringGetLength")]
    internal static partial nint StringLength(nint text);

    /// <summary>Native <c>CFStringGetCharacters</c>.</summary>
    /// <param name="text">The string.</param>
    /// <param name="range">The code units to copy.</param>
    /// <param name="destination">Receives them.</param>
    [LibraryImport(CoreFoundation, EntryPoint = "CFStringGetCharacters")]
    internal static partial void StringCharacters(nint text, CoreFoundationRange range, Span<ushort> destination);

    /// <summary>Native <c>MTLCreateSystemDefaultDevice</c>.</summary>
    /// <returns>The GPU, which the caller owns, or 0 when the machine has none Metal can use.</returns>
    [LibraryImport(Metal, EntryPoint = "MTLCreateSystemDefaultDevice")]
    internal static partial nint CreateSystemDefaultDevice();

    /// <summary>Native <c>objc_msgSend</c> that returns an object or another pointer-sized value.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The result.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint Send(nint receiver, nint selector);

    /// <summary>Native <c>objc_msgSend</c> with one pointer-sized argument that returns a pointer-sized value.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The result.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint Send(nint receiver, nint selector, nint argument);

    /// <summary>Native <c>objc_msgSend</c> with two pointer-sized arguments that returns a pointer-sized value.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <returns>The result.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint Send(nint receiver, nint selector, nint first, nint second);

    /// <summary>Native <c>objc_msgSend</c> with three pointer-sized arguments that returns a pointer-sized value.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <param name="third">The third argument.</param>
    /// <returns>The result.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint Send(nint receiver, nint selector, nint first, nint second, nint third);

    /// <summary>Native <c>objc_msgSend</c> with an object and an error out parameter, such as <c>newRenderPipelineStateWithDescriptor:error:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    /// <param name="error">Receives the autoreleased error, or 0.</param>
    /// <returns>The result.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint Send(nint receiver, nint selector, nint argument, out nint error);

    /// <summary>Native <c>objc_msgSend</c> with two objects and an error out parameter, such as <c>newLibraryWithSource:options:error:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <param name="error">Receives the autoreleased error, or 0.</param>
    /// <returns>The result.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint Send(nint receiver, nint selector, nint first, nint second, out nint error);

    /// <summary>Native <c>objc_msgSend</c> that returns an <c>NSUInteger</c>, such as a command buffer's <c>status</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The value, which is 64 bits wide on every Mac.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nuint SendUnsigned(nint receiver, nint selector);

    /// <summary>Native <c>objc_msgSend</c> with two unsigned integers that returns an object, such as <c>newBufferWithLength:options:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <returns>The result.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendUnsigned(nint receiver, nint selector, nuint first, nuint second);

    /// <summary>Native <c>objc_msgSend</c> with an unsigned integer that returns an object, such as <c>objectAtIndexedSubscript:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The result.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendUnsigned(nint receiver, nint selector, nuint argument);

    /// <summary>Native <c>texture2DDescriptorWithPixelFormat:width:height:mipmapped:</c>.</summary>
    /// <param name="receiver">The <c>MTLTextureDescriptor</c> class.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="format">The pixel format.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="mipmapped">1 for a mipmapped texture.</param>
    /// <returns>The autoreleased descriptor.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendTextureDescriptor(nint receiver, nint selector, nuint format, nuint width, nuint height, byte mipmapped);

    /// <summary>Native <c>objc_msgSend</c> with no result.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoid(nint receiver, nint selector);

    /// <summary>Native <c>objc_msgSend</c> with a pointer-sized argument and no result.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoid(nint receiver, nint selector, nint argument);

    /// <summary>Native <c>objc_msgSend</c> with two pointer-sized arguments and no result.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoid(nint receiver, nint selector, nint first, nint second);

    /// <summary>Native <c>objc_msgSend</c> with an unsigned integer and no result, such as a setter of an enum property.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoidUnsigned(nint receiver, nint selector, nuint argument);

    /// <summary>Native <c>objc_msgSend</c> with a <c>BOOL</c> and no result.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">1 for <c>YES</c>, 0 for <c>NO</c>.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoidBoolean(nint receiver, nint selector, byte argument);

    /// <summary>Native <c>objc_msgSend</c> with a <c>double</c> and no result, such as <c>setContentsScale:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoidDouble(nint receiver, nint selector, double argument);

    /// <summary>Native <c>objc_msgSend</c> with a <c>CGSize</c> and no result, such as <c>setDrawableSize:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="size">The size, two doubles passed in floating point registers.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoidSize(nint receiver, nint selector, CoreGraphicsSize size);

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

    /// <summary>Native <c>setVertexBytes:length:atIndex:</c>. Metal copies the bytes during the call, so the span need only live that long.</summary>
    /// <param name="receiver">The render command encoder.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="bytes">The bytes. A span of a blittable type is passed as the address of its first element, the one native argument <c>const void *bytes</c> takes.</param>
    /// <param name="length">The number of bytes.</param>
    /// <param name="index">The buffer index.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVertexBytes(nint receiver, nint selector, ReadOnlySpan<float> bytes, nuint length, nuint index);

    /// <summary>Native <c>drawPrimitives:vertexStart:vertexCount:</c>.</summary>
    /// <param name="receiver">The render command encoder.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="primitive">The primitive type.</param>
    /// <param name="start">The first vertex.</param>
    /// <param name="count">The number of vertices.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendDraw(nint receiver, nint selector, nuint primitive, nuint start, nuint count);

    /// <summary>Native <c>setScissorRect:</c>.</summary>
    /// <param name="receiver">The render command encoder.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="scissor">The rectangle, 32 bytes, which is passed in memory.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendScissor(nint receiver, nint selector, MetalScissor scissor);

    /// <summary>Native <c>setClearColor:</c>.</summary>
    /// <param name="receiver">The colour attachment.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="color">The colour, four doubles: passed in floating point registers.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendClearColor(nint receiver, nint selector, MetalClearColor color);

    /// <summary>Native <c>replaceRegion:mipmapLevel:withBytes:bytesPerRow:</c>, which copies the bytes before it returns.</summary>
    /// <param name="receiver">The texture.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="region">The region, 48 bytes, which is passed in memory.</param>
    /// <param name="level">The mipmap level.</param>
    /// <param name="pixels">The pixels, passed as the address of the first byte.</param>
    /// <param name="bytesPerRow">The bytes of one line.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendReplaceRegion(nint receiver, nint selector, MetalRegion region, nuint level, ReadOnlySpan<byte> pixels, nuint bytesPerRow);

    /// <summary>Native <c>getBytes:bytesPerRow:fromRegion:mipmapLevel:</c>, which copies into the bytes before it returns.</summary>
    /// <param name="receiver">The texture.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="pixels">Receives the pixels, passed as the address of the first byte.</param>
    /// <param name="bytesPerRow">The bytes of one line.</param>
    /// <param name="region">The region.</param>
    /// <param name="level">The mipmap level.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendGetBytes(nint receiver, nint selector, Span<byte> pixels, nuint bytesPerRow, MetalRegion region, nuint level);

    /// <summary>Native <c>objc_msgSend</c> that returns a <c>BOOL</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>1 for <c>YES</c>, 0 for <c>NO</c>.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial byte SendBoolean(nint receiver, nint selector);

    /// <summary>Native <c>objc_msgSend</c> with an object that returns a <c>BOOL</c>, such as <c>isKindOfClass:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>1 for <c>YES</c>, 0 for <c>NO</c>.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial byte SendBoolean(nint receiver, nint selector, nint argument);

    /// <summary>Native <c>objc_msgSend</c> that returns a <c>double</c>, such as <c>backingScaleFactor</c>. Only x86's <c>long double</c> needs <c>objc_msgSend_fpret</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The value.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial double SendDouble(nint receiver, nint selector);
}
