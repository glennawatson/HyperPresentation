// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Turns a property of an object into an observable of its values, for the code a JSON layout generates. An object that implements
/// <see cref="INotifyPropertyChanged"/> reports every later change; any other object gives its value once.
/// </summary>
public static class PropertyChanges
{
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
        return new PropertyObservable<TSource, TValue>(source, propertyName, read);
    }

    /// <summary>Gets whether a change report covers a property: it names the property, or names none, which means every property.</summary>
    /// <param name="reported">The name the report carries.</param>
    /// <param name="propertyName">The property's name.</param>
    /// <returns><see langword="true"/> when the property may have changed.</returns>
    public static bool Covers(string? reported, string propertyName) =>
        string.IsNullOrEmpty(reported) || string.Equals(reported, propertyName, StringComparison.Ordinal);
}
