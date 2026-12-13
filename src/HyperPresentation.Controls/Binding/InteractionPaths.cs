// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Answers an interaction a layout reaches through a path, such as <c>SelectedTab.Signatures.ShowInteraction</c>, for the code
/// a JSON layout generates. The handler stays on the latest interaction the path gives, so it moves when an owner on the path is
/// replaced.
/// </summary>
public static class InteractionPaths
{
    /// <summary>Keeps a handler registered on the latest interaction a path gives.</summary>
    /// <typeparam name="T">The interaction's type.</typeparam>
    /// <param name="interactions">The interactions, or <see langword="null"/> while a step of the path is missing.</param>
    /// <param name="register">Registers the handler on one interaction and gives the registration.</param>
    /// <param name="onError">Takes a failure of the path or of a registration.</param>
    /// <returns>The registration; dispose it to stop answering.</returns>
    public static InteractionRegistration<T> Follow<T>(IObservable<T?> interactions, Func<T, IDisposable> register, Action<Exception> onError)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(interactions);
        ArgumentNullException.ThrowIfNull(register);
        ArgumentNullException.ThrowIfNull(onError);
        var registration = new InteractionRegistration<T>(register, onError);
        registration.Source = interactions.SubscribeSafe(registration.Answer, onError);
        return registration;
    }
}
