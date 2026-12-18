// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Shell;

/// <summary>Wraps the COM objects the Shell hands out as generated interfaces and releases them when the caller says so.</summary>
/// <remarks>Internal: it only serves the Shell dialogs, and the objects it makes are the internal Shell interfaces.</remarks>
[SupportedOSPlatform("windows")]
internal static class ShellComObjects
{
    /// <summary>Makes and finds the wrappers of COM objects.</summary>
    private static readonly StrategyBasedComWrappers Wrappers = new();

    /// <summary>Wraps a COM object the caller owns, and gives up the caller's own reference to it.</summary>
    /// <typeparam name="T">The generated COM interface to use it as.</typeparam>
    /// <param name="owned">The object, with one reference that belongs to the caller.</param>
    /// <returns>The wrapper, which the caller releases with <see cref="Release"/>.</returns>
    internal static T Take<T>(nint owned)
        where T : class
    {
        var wrapper = Wrappers.GetOrCreateObjectForComInstance(owned, CreateObjectFlags.UniqueInstance);
        _ = Marshal.Release(owned);
        return (T)wrapper;
    }

    /// <summary>Lets go of a wrapper's COM object now instead of when the garbage collector runs.</summary>
    /// <param name="wrapper">The wrapper made by <see cref="Take{T}"/> or returned by a generated interface.</param>
    internal static void Release(object wrapper)
    {
        if (wrapper is ComObject comObject)
        {
            comObject.FinalRelease();
        }
    }
}
