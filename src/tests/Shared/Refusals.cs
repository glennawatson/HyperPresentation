// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>Runs fuzzed calls that may refuse input outside their contract, and lets every other failure escape.</summary>
internal static class Refusals
{
    /// <summary>
    /// Runs an action, swallowing only the documented refusals: an argument, state or input format exception, or a cancellation asked for.
    /// </summary>
    /// <param name="action">The action.</param>
    internal static void Allow(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        try
        {
            action();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or FormatException or OperationCanceledException)
        {
            // A member refused an argument outside its contract.
        }
    }
}
