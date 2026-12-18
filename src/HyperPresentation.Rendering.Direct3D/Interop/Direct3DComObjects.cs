// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace HyperPresentation.Rendering.Direct3D.Interop;

/// <summary>Wraps the COM objects Direct3D and DXGI make as generated interfaces, and lets go of them when the caller says so.</summary>
public static class Direct3DComObjects
{
    /// <summary>Makes and finds the wrappers of COM objects.</summary>
    private static readonly StrategyBasedComWrappers Wrappers = new();

    /// <summary>Wraps a COM object the caller owns, and gives up the caller's own reference to it.</summary>
    /// <typeparam name="T">The generated COM interface to use it as.</typeparam>
    /// <param name="owned">The object, with one reference that belongs to the caller.</param>
    /// <param name="wrapper">Receives the wrapper, which the caller lets go of with <see cref="Release"/>.</param>
    public static void Take<T>(nint owned, out T wrapper)
        where T : class
    {
        Wrap(owned, out wrapper);
        _ = Marshal.Release(owned);
    }

    /// <summary>Wraps a COM object the caller keeps owning. The wrapper holds a reference of its own.</summary>
    /// <typeparam name="T">The generated COM interface to use it as.</typeparam>
    /// <param name="borrowed">The object, which stays alive as long as the caller holds its reference.</param>
    /// <param name="wrapper">Receives the wrapper, which the caller lets go of with <see cref="Release"/>.</param>
    public static void Wrap<T>(nint borrowed, out T wrapper)
        where T : class
    {
        var made = Wrappers.GetOrCreateObjectForComInstance(borrowed, CreateObjectFlags.UniqueInstance);
        wrapper = (T)made;
    }

    /// <summary>Lets go of a wrapper's COM object now instead of when the garbage collector runs.</summary>
    /// <param name="wrapper">The wrapper made by <see cref="Take{T}"/>, or <see langword="null"/>.</param>
    public static void Release(object? wrapper)
    {
        if (wrapper is ComObject comObject)
        {
            comObject.FinalRelease();
        }
    }
}
