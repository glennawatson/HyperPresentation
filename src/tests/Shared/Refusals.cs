// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;

namespace HyperPresentation.Testing;

/// <summary>Runs fuzzed calls that may refuse input outside their contract, and lets every other failure escape.</summary>
internal static class Refusals
{
    /// <summary>Runs an action, swallowing only the documented refusals: an argument or state exception, directly or through reflection.</summary>
    /// <param name="action">The action.</param>
    internal static void Allow(Action action)
    {
        try
        {
            action();
        }
        catch (TargetInvocationException exception) when (IsRefusal(exception.InnerException))
        {
            // A member called through reflection refused an argument outside its contract.
        }
        catch (Exception exception) when (IsRefusal(exception))
        {
            // A member refused an argument outside its contract.
        }
    }

    /// <summary>Gets whether an exception is a documented refusal: bad input or state, or a cancellation the caller already asked for.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns>Whether it refuses bad input or state, or stops for a cancelled token.</returns>
    private static bool IsRefusal(Exception? exception) => exception is ArgumentException or InvalidOperationException or OperationCanceledException;
}
