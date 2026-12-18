// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Follows a dotted binding path such as <c>SelectedTab.Title</c> for the code a JSON layout generates: each step follows the
/// object the step before it gives, so a change anywhere along the path reaches the element.
/// </summary>
public static class BindingPaths
{
    /// <summary>Follows one more step of a path from the objects the path so far gives.</summary>
    /// <typeparam name="TOwner">The type of the objects the path so far gives.</typeparam>
    /// <typeparam name="TValue">The type of the next step's values.</typeparam>
    /// <param name="owners">The objects the path so far gives.</param>
    /// <param name="next">Observes the next step of one object; pass a <see langword="static"/> lambda.</param>
    /// <param name="fallback">The value given while the path so far gives <see langword="null"/>.</param>
    /// <returns>The next step's values, from the latest object only.</returns>
    public static IObservable<TValue> Then<TOwner, TValue>(IObservable<TOwner?> owners, Func<TOwner, IObservable<TValue>> next, TValue fallback)
    {
        ArgumentNullException.ThrowIfNull(owners);
        ArgumentNullException.ThrowIfNull(next);

        // Select then Switch, not SwitchSelect: SwitchSelect passes over a null owner, which would leave the last owner's values showing.
        return owners.Select(owner => owner is null ? Signal.Return(fallback) : next(owner)).Switch();
    }

    /// <summary>Writes the user's changes to the last step of a path, on whichever object the path gives at the time.</summary>
    /// <typeparam name="TOwner">The type of the objects that own the last step.</typeparam>
    /// <typeparam name="TValue">The type of the changes.</typeparam>
    /// <param name="owners">The objects that own the last step.</param>
    /// <param name="changes">The user's changes.</param>
    /// <param name="write">Writes one change to one object; pass a <see langword="static"/> lambda.</param>
    /// <param name="onError">Takes a failure of either source.</param>
    /// <returns>The subscriptions; dispose them to stop writing.</returns>
    public static IDisposable WriteBack<TOwner, TValue>(IObservable<TOwner?> owners, IObservable<TValue> changes, Action<TOwner, TValue> write, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(owners);
        ArgumentNullException.ThrowIfNull(changes);
        ArgumentNullException.ThrowIfNull(write);
        ArgumentNullException.ThrowIfNull(onError);
        var latest = new LatestOwner<TOwner>();
        var bindings = new ReactiveUI.Primitives.Disposables.MultipleDisposable
        {
            owners.SubscribeSafe(owner => latest.Owner = owner, onError),
            changes.SubscribeSafe(value => Write(latest.Owner, value, write), onError),
        };
        return bindings;
    }

    /// <summary>Writes one change to the object that owns it, when there is one.</summary>
    /// <typeparam name="TOwner">The owner's type.</typeparam>
    /// <typeparam name="TValue">The change's type.</typeparam>
    /// <param name="owner">The owner, or <see langword="null"/>.</param>
    /// <param name="value">The change.</param>
    /// <param name="write">Writes it.</param>
    public static void Write<TOwner, TValue>(TOwner? owner, TValue value, Action<TOwner, TValue> write)
    {
        if (owner is not null)
        {
            write(owner, value);
        }
    }
}
