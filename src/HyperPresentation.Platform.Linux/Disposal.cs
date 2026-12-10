// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Platform.Linux;

/// <summary>Keeps a resource that passes a check and disposes one that does not, such as a GPU context that cannot draw to the window.</summary>
internal static class Disposal
{
    /// <summary>Keeps a resource when it passes a check, and disposes it otherwise.</summary>
    /// <typeparam name="T">The type of the resource.</typeparam>
    /// <param name="value">The resource, or <see langword="null"/> when none was made.</param>
    /// <param name="keep">The check.</param>
    /// <returns>The resource, or <see langword="null"/> when there was none or it was disposed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static T? KeepIf<T>(T? value, Func<T, bool> keep)
        where T : class, IDisposable => KeepIf(value, keep, static (resource, check) => check(resource));

    /// <summary>Keeps a resource when it passes a check that needs some state, and disposes it otherwise.</summary>
    /// <typeparam name="T">The type of the resource.</typeparam>
    /// <typeparam name="TState">The type of the state the check needs.</typeparam>
    /// <param name="value">The resource, or <see langword="null"/> when none was made.</param>
    /// <param name="state">The state the check needs.</param>
    /// <param name="keep">The check.</param>
    /// <returns>The resource, or <see langword="null"/> when there was none or it was disposed.</returns>
    internal static T? KeepIf<T, TState>(T? value, TState state, Func<T, TState, bool> keep)
        where T : class, IDisposable
    {
        ArgumentNullException.ThrowIfNull(keep);
        if (value is null || keep(value, state))
        {
            return value;
        }

        value.Dispose();
        return null;
    }
}
