// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using BenchmarkDotNet.Attributes;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures the ways the native layers call native functions by address and give native code a callback: a function pointer, a cached
/// delegate and a source generated import for calls out, and an <c>UnmanagedCallersOnly</c> address and a delegate address for callbacks.
/// The callbacks run inside <c>qsort</c>, which calls back for each comparison.
/// </summary>
/// <remarks>
/// A delegate made on every call (<c>Marshal.GetDelegateForFunctionPointer</c>) was also measured once, at 52 to 55 ns and 56 bytes a call,
/// and was taken out because the allocation audit rightly reports it.
/// </remarks>
public unsafe partial class NativeCallBenchmarks
{
    /// <summary>The number of values <c>qsort</c> sorts, so each sort makes many callbacks.</summary>
    private const int SortCount = 16;

    /// <summary>The size of one value.</summary>
    private const int ValueSize = sizeof(int);

    /// <summary>The value the absolute value call reads.</summary>
    private const int Negative = -7;

    /// <summary>The value that fills the unsorted array, counting down.</summary>
    private const int FirstValue = 100;

    /// <summary>The C library on Linux.</summary>
    private const string CLibrary = "libc.so.6";

    /// <summary>The values in the order the sort starts from.</summary>
    private readonly int[] _unsorted = new int[SortCount];

    /// <summary>The values being sorted.</summary>
    private readonly int[] _values = new int[SortCount];

    /// <summary>The address of <c>abs</c>.</summary>
    private nint _absAddress;

    /// <summary>A delegate over <c>abs</c>, made once.</summary>
    private AbsCall _absDelegate = null!;

    /// <summary>The comparison as a delegate, rooted for as long as native code may call it.</summary>
    private CompareCall _compareDelegate = null!;

    /// <summary>The address of <see cref="_compareDelegate"/>, got once.</summary>
    private nint _compareDelegateAddress;

    /// <summary>The comparison as a function type for the cost of making a delegate address on every sort.</summary>
    private CompareCall _compareForAddress = null!;

    /// <summary>The delegate type of <c>abs</c>.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Its absolute value.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int AbsCall(int value);

    /// <summary>The delegate type of a <c>qsort</c> comparison.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>Less than, equal to or greater than zero.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int CompareCall(in int left, in int right);

    /// <summary>Finds the functions and makes the delegates.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var library = NativeLibrary.Load(CLibrary);
        _absAddress = NativeLibrary.GetExport(library, "abs");
        _absDelegate = Marshal.GetDelegateForFunctionPointer<AbsCall>(_absAddress);
        _compareDelegate = CompareValues;
        _compareDelegateAddress = Marshal.GetFunctionPointerForDelegate(_compareDelegate);
        _compareForAddress = CompareValues;
        for (var i = 0; i < SortCount; i++)
        {
            _unsorted[i] = FirstValue - i;
        }
    }

    /// <summary>Calls <c>abs</c> through a function pointer.</summary>
    /// <returns>The result.</returns>
    [Benchmark(Baseline = true)]
    public int CallFunctionPointer() => ((delegate* unmanaged[Cdecl]<int, int>)_absAddress)(Negative);

    /// <summary>Calls <c>abs</c> through a delegate made once.</summary>
    /// <returns>The result.</returns>
    [Benchmark]
    public int CallCachedDelegate() => _absDelegate(Negative);

    /// <summary>Calls <c>abs</c> through a source generated import.</summary>
    /// <returns>The result.</returns>
    [Benchmark]
    public int CallLibraryImport() => NativeMethods.Abs(Negative);

    /// <summary>Sorts with a comparison reached through an <c>UnmanagedCallersOnly</c> address.</summary>
    /// <returns>The first value after the sort.</returns>
    [Benchmark]
    public int SortWithUnmanagedCallersOnly()
    {
        _unsorted.CopyTo(_values, 0);
        NativeMethods.QuickSort(_values, SortCount, ValueSize, (nint)(delegate* unmanaged[Cdecl]<int*, int*, int>)&CompareUnmanaged);
        return _values[0];
    }

    /// <summary>Sorts with a comparison reached through the address of a rooted delegate got once.</summary>
    /// <returns>The first value after the sort.</returns>
    [Benchmark]
    public int SortWithCachedDelegateAddress()
    {
        _unsorted.CopyTo(_values, 0);
        NativeMethods.QuickSort(_values, SortCount, ValueSize, _compareDelegateAddress);
        return _values[0];
    }

    /// <summary>Sorts with a comparison whose delegate address is asked for on every sort.</summary>
    /// <returns>The first value after the sort.</returns>
    [Benchmark]
    public int SortWithDelegateAddressPerSort()
    {
        _unsorted.CopyTo(_values, 0);
        NativeMethods.QuickSort(_values, SortCount, ValueSize, Marshal.GetFunctionPointerForDelegate(_compareForAddress));
        return _values[0];
    }

    /// <summary>Compares two values for <c>qsort</c>, as a function native code calls directly.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>Less than, equal to or greater than zero.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int CompareUnmanaged(int* left, int* right) => (*left).CompareTo(*right);

    /// <summary>Compares two values for <c>qsort</c>, as a delegate.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>Less than, equal to or greater than zero.</returns>
    private static int CompareValues(in int left, in int right) => left.CompareTo(right);

    /// <summary>The C library functions the benchmarks call.</summary>
    internal static partial class NativeMethods
    {
        /// <summary>Native <c>abs</c>.</summary>
        /// <param name="value">The value.</param>
        /// <returns>Its absolute value.</returns>
        [LibraryImport(CLibrary, EntryPoint = "abs")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int Abs(int value);

        /// <summary>Native <c>qsort</c>.</summary>
        /// <param name="values">The values to sort.</param>
        /// <param name="count">The number of values.</param>
        /// <param name="size">The size of one value.</param>
        /// <param name="compare">The address of the comparison.</param>
        [LibraryImport(CLibrary, EntryPoint = "qsort")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void QuickSort(Span<int> values, nuint count, nuint size, nint compare);
    }
}
