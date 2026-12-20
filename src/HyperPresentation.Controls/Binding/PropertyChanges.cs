// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Turns a property of an object into an observable of its values, for the code a JSON layout generates. An object that implements
/// <see cref="INotifyPropertyChanged"/> reports every later change; any other object gives its value once.
/// </summary>
public static class PropertyChanges
{
    /// <summary>
    /// The names each followed object reports. An object has one handler however many of its properties are followed: an event copies its
    /// whole list when a handler is taken off, so showing another document in a window of many bindings took a copy for each.
    /// </summary>
    private static readonly ConditionalWeakTable<INotifyPropertyChanged, AutoShareSignal<string?>> Reports = [];

    /// <summary>Observes one property of an object.</summary>
    /// <typeparam name="TSource">The object's type.</typeparam>
    /// <typeparam name="TValue">The property's type.</typeparam>
    /// <param name="source">The object.</param>
    /// <param name="propertyName">The property's name, as <see cref="PropertyChangedEventArgs.PropertyName"/> reports it.</param>
    /// <param name="read">Reads the property; pass a <see langword="static"/> lambda.</param>
    /// <returns>The values: the current one on subscribing, then one for each change the object reports.</returns>
    public static IObservable<TValue> Observe<TSource, TValue>(TSource source, [StringLength(int.MaxValue, MinimumLength = 1)] string propertyName, Func<TSource, TValue> read)
        where TSource : class
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrEmpty(propertyName);
        ArgumentNullException.ThrowIfNull(read);
        return new FusedMapSignal<TSource, TValue>(new CurrentValueSignal<TSource>(() => source, changed => Follow(source, propertyName, changed)), read);
    }

    /// <summary>Observes one more property of a path, on the objects the path so far gives.</summary>
    /// <typeparam name="TOwner">The type of the objects the path so far gives.</typeparam>
    /// <typeparam name="TValue">The property's type.</typeparam>
    /// <param name="owners">The objects the path so far gives.</param>
    /// <param name="propertyName">The property's name.</param>
    /// <param name="read">Reads the property; pass a <see langword="static"/> lambda.</param>
    /// <param name="fallback">The value given while the path so far gives <see langword="null"/>.</param>
    /// <returns>The property's values, from the latest object only.</returns>
    public static IObservable<TValue> Then<TOwner, TValue>(IObservable<TOwner?> owners, [StringLength(int.MaxValue, MinimumLength = 1)] string propertyName, Func<TOwner, TValue> read, TValue fallback)
        where TOwner : class
    {
        ArgumentNullException.ThrowIfNull(owners);
        ArgumentException.ThrowIfNullOrEmpty(propertyName);
        ArgumentNullException.ThrowIfNull(read);
        return new SwitchMapSignal<TOwner?, TValue>(owners, owner => owner is null ? new ImmediateReturnSignal<TValue>(fallback) : Observe(owner, propertyName, read));
    }

    /// <summary>Gets whether a change report covers a property: it names the property, or names none, which means every property.</summary>
    /// <param name="reported">The name the report carries.</param>
    /// <param name="propertyName">The property's name.</param>
    /// <returns><see langword="true"/> when the property may have changed.</returns>
    public static bool Covers(string? reported, string propertyName) =>
        string.IsNullOrEmpty(reported) || string.Equals(reported, propertyName, StringComparison.Ordinal);

    /// <summary>Follows the change reports of an object that cover a property.</summary>
    /// <param name="source">The object.</param>
    /// <param name="propertyName">The property's name.</param>
    /// <param name="changed">Called for each.</param>
    /// <returns>Stops following when disposed.</returns>
    private static IDisposable Follow(object source, string propertyName, Action changed) =>
        source is INotifyPropertyChanged notifier
            ? Reports.GetValue(notifier, ReportsOf).Subscribe(reported =>
            {
                if (Covers(reported, propertyName))
                {
                    changed();
                }
            })
            : EmptyDisposable.Instance;

    /// <summary>Makes the signal of the names an object reports, which listens to the object only while something subscribes.</summary>
    /// <param name="notifier">The object.</param>
    /// <returns>The signal.</returns>
    private static AutoShareSignal<string?> ReportsOf(INotifyPropertyChanged notifier) =>
        new(AutoShareSignal<string?>.CreateConnectable(new FromEventConversionSignal<PropertyChangedEventHandler, PropertyChangedEventHandler, string?>(
            static handler => handler,
            handler => notifier.PropertyChanged += handler,
            handler => notifier.PropertyChanged -= handler,
            static observer => (_, args) => observer.OnNext(args.PropertyName),
            null)));
}
