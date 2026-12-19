// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Rendering;

/// <summary>Tells the kinds of drawing failure apart.</summary>
internal static class BackendFailures
{
    /// <summary>Keeps a backend only when it is of the kind the lost one was.</summary>
    /// <param name="made">The backend, or <see langword="null"/>.</param>
    /// <param name="kind">The kind.</param>
    /// <returns>The backend, or <see langword="null"/> after disposing one of another kind.</returns>
    internal static IRenderBackend? OfKind(IRenderBackend? made, RenderBackendKind kind)
    {
        if (made is null || made.Kind == kind)
        {
            return made;
        }

        made.Dispose();
        return null;
    }
}
