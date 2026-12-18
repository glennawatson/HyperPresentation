// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;

namespace HyperPresentation.Controls.Binding;

/// <summary>The values of one property of an object, made by <see cref="PropertyChanges.Observe"/>.</summary>
/// <typeparam name="TSource">The object's type.</typeparam>
/// <typeparam name="TValue">The property's type.</typeparam>
[DebuggerDisplay("PropertyObservable: {PropertyName}")]
public sealed class PropertyObservable<TSource, TValue> : IObservable<TValue>
    where TSource : class
{
    /// <summary>Reads the property.</summary>
    private readonly Func<TSource, TValue> _read;

    /// <summary>Initializes a new instance of the <see cref="PropertyObservable{TSource, TValue}"/> class.</summary>
    /// <param name="source">The object.</param>
    /// <param name="propertyName">The property's name.</param>
    /// <param name="read">Reads the property.</param>
    public PropertyObservable(TSource source, [StringLength(int.MaxValue, MinimumLength = 1)] string propertyName, Func<TSource, TValue> read)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrEmpty(propertyName);
        ArgumentNullException.ThrowIfNull(read);
        Source = source;
        PropertyName = propertyName;
        _read = read;
    }

    /// <summary>Gets the object.</summary>
    public TSource Source { get; }

    /// <summary>Gets the property's name.</summary>
    public string PropertyName { get; }

    /// <inheritdoc/>
    public IDisposable Subscribe(IObserver<TValue> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        var subscription = new PropertySubscription<TSource, TValue>(Source, PropertyName, observer, _read);
        subscription.Start();
        return subscription;
    }
}
