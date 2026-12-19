// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Metal.Interop;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Rendering.Metal;

/// <summary>Finds the shader functions of a Metal library.</summary>
internal static class MetalLibraries
{
    /// <summary>Gets the handle of an object for a call that takes one, or 0 for none.</summary>
    /// <param name="value">The object.</param>
    /// <returns>The handle.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static nint HandleOf(ObjectiveCReference? value) => ObjectiveCReference.ObjectOf(value).ToPointer();

    /// <summary>Makes a shader function.</summary>
    /// <param name="holds">Gives the function back.</param>
    /// <param name="library">The compiled library.</param>
    /// <param name="name">The function's name.</param>
    /// <returns>The function, or <see langword="null"/> when the library has none of that name.</returns>
    internal static ObjectiveCReference? Function(IObjectiveCHolds holds, ObjectiveCObject library, string name)
    {
        using var text = FoundationStrings.Create(holds, name);
        return ObjectiveCReference.Adopt(holds, ObjectiveCMessages.Send(library, Selectors.NewFunctionWithName, ObjectiveCReference.ObjectOf(text)).ToPointer());
    }
}
