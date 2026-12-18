// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>
/// Hands a value over at run time, for a test that gives a control a value outside its declared limits to check what the
/// control does with it. The analyzer checks constants only.
/// </summary>
internal static class AtRunTime
{
    /// <summary>Takes a value that is a constant where it is written.</summary>
    /// <typeparam name="T">The value's type.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>What was given, which is no longer a constant.</returns>
    internal static T Value<T>(T value) => value;
}
