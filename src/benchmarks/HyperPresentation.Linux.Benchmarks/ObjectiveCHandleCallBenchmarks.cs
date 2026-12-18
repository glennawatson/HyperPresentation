// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using BenchmarkDotNet.Attributes;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures the ways the Metal and Cocoa layers could pass an object and a buffer to a typed <c>objc_msgSend</c> import, with C library
/// functions of the same shape standing in, as there is no Objective-C runtime on Linux: <c>labs</c> takes and returns one pointer-sized
/// value as a message with no arguments does, and <c>memchr</c> reads a buffer as <c>setVertexBytes:length:atIndex:</c> does.
/// </summary>
/// <remarks>
/// The object is passed as the address an <see cref="ObjectiveCReference"/> holds, which is what the layers do, through a function
/// pointer and a source-generated import, and as the reference itself, which the generated code turns into a guarded add and release
/// of the handle around the call. A classic <c>DllImport</c>, which the .NET macOS bindings generate, is not measured: for these
/// blittable signatures the source generator emits exactly such an import, and the analyzers refuse a hand-written one. The cost of the
/// message itself, the runtime's method lookup, can only be measured on a Mac.
/// </remarks>
public unsafe partial class ObjectiveCHandleCallBenchmarks
{
    /// <summary>The C library on Linux.</summary>
    private const string CLibrary = "libc.so.6";

    /// <summary>The address the reference holds; positive, so <c>labs</c> returns it unchanged.</summary>
    private const nint Address = 0x1000;

    /// <summary>The bytes of the buffer, as many as a quad's four vertices of five floats.</summary>
    private const int BufferBytes = 80;

    /// <summary>The byte searched for, which the zeroed buffer does not hold, so <c>memchr</c> reads it all.</summary>
    private const int Missing = 1;

    /// <summary>The buffer passed to native code.</summary>
    private readonly byte[] _buffer = new byte[BufferBytes];

    /// <summary>The address of <c>labs</c>.</summary>
    private nint _absoluteAddress;

    /// <summary>The address of <c>memchr</c>.</summary>
    private nint _findByteAddress;

    /// <summary>The reference whose address is passed.</summary>
    private ObjectiveCReference _reference = null!;

    /// <summary>Finds the functions and makes the reference.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var library = NativeLibrary.Load(CLibrary);
        _absoluteAddress = NativeLibrary.GetExport(library, "labs");
        _findByteAddress = NativeLibrary.GetExport(library, "memchr");
        _reference = ObjectiveCReference.Adopt(new UncountedHolds(), Address)!;
    }

    /// <summary>Gives back the reference.</summary>
    [GlobalCleanup]
    public void Cleanup() => _reference.Dispose();

    /// <summary>Passes the reference's address through a function pointer.</summary>
    /// <returns>The result.</returns>
    [Benchmark(Baseline = true)]
    public nint PassAddressThroughFunctionPointer() => ((delegate* unmanaged<nint, nint>)_absoluteAddress)(_reference.Object.ToPointer());

    /// <summary>Passes the reference's address through a source-generated import, as the layers do.</summary>
    /// <returns>The result.</returns>
    [Benchmark]
    public nint PassAddressThroughLibraryImport() => NativeMethods.Absolute(_reference.Object.ToPointer());

    /// <summary>Passes the reference itself, which the generated code guards with an add and a release of the handle.</summary>
    /// <returns>The result.</returns>
    [Benchmark]
    public nint PassSafeHandleThroughLibraryImport() => NativeMethods.Absolute(_reference);

    /// <summary>Passes a buffer as a span, which the generated code pins.</summary>
    /// <returns>The result.</returns>
    [Benchmark]
    public nint PassSpanThroughLibraryImport() => NativeMethods.FindByte(_buffer, Missing, BufferBytes);

    /// <summary>Passes a buffer pinned by hand through a function pointer.</summary>
    /// <returns>The result.</returns>
    [Benchmark]
    public nint PassPinnedBufferThroughFunctionPointer()
    {
        fixed (byte* bytes = _buffer)
        {
            return ((delegate* unmanaged<byte*, int, nuint, nint>)_findByteAddress)(bytes, Missing, BufferBytes);
        }
    }

    /// <summary>The C library functions, through source-generated imports.</summary>
    internal static partial class NativeMethods
    {
        /// <summary>Native <c>labs</c>.</summary>
        /// <param name="value">The value.</param>
        /// <returns>Its absolute value.</returns>
        [LibraryImport(CLibrary, EntryPoint = "labs")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint Absolute(nint value);

        /// <summary>Native <c>labs</c>, given a reference whose handle is passed.</summary>
        /// <param name="value">The reference.</param>
        /// <returns>The absolute value of its handle.</returns>
        [LibraryImport(CLibrary, EntryPoint = "labs")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint Absolute(ObjectiveCReference value);

        /// <summary>Native <c>memchr</c>.</summary>
        /// <param name="bytes">The bytes.</param>
        /// <param name="value">The byte to find.</param>
        /// <param name="length">The bytes to read.</param>
        /// <returns>The address of the byte, or 0.</returns>
        [LibraryImport(CLibrary, EntryPoint = "memchr")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint FindByte(ReadOnlySpan<byte> bytes, int value, nuint length);
    }

    /// <summary>Takes and gives back no holds, as the address stands for no real object.</summary>
    private sealed class UncountedHolds : IObjectiveCHolds
    {
        /// <inheritdoc/>
        public void Retain(nint handle)
        {
            // The address is no object, so there is nothing to hold.
        }

        /// <inheritdoc/>
        public void Release(nint handle)
        {
            // The address is no object, so there is nothing to give back.
        }
    }
}
