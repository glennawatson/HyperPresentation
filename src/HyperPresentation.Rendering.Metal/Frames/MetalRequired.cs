// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal;

/// <summary>Turns the null Metal answers with when it cannot make an object into a failure that says what was not made.</summary>
public static class MetalRequired
{
    /// <summary>Checks that Metal made an object.</summary>
    /// <typeparam name="T">The type of the object.</typeparam>
    /// <param name="value">The object, or <see langword="null"/> when Metal made none.</param>
    /// <param name="what">What was asked for, such as "command buffer".</param>
    /// <returns>The object.</returns>
    /// <exception cref="InvalidOperationException">Metal made no object.</exception>
    public static T Made<T>(T? value, string what)
        where T : class => value ?? throw new InvalidOperationException($"Metal made no {what}.");
}
