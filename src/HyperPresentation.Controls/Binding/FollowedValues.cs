// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Binding;

/// <summary>The values of one property of an object, made by <see cref="FollowedProperties.Observe"/>.</summary>
/// <typeparam name="TSource">The object's type.</typeparam>
/// <typeparam name="TValue">The property's type.</typeparam>
/// <param name="properties">The properties the view follows.</param>
/// <param name="source">The object.</param>
/// <param name="propertyName">The property's name.</param>
/// <param name="read">Reads the property.</param>
[DebuggerDisplay("FollowedValues")]
internal sealed class FollowedValues<TSource, TValue>(FollowedProperties properties, TSource source, string propertyName, Func<TSource, TValue> read) : IObservable<TValue>
    where TSource : class
{
    /// <inheritdoc/>
    public IDisposable Subscribe(IObserver<TValue> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        var value = new FollowedValue<TSource, TValue>(properties, propertyName, read, default!, observer);
        value.OnNext(source);
        return value;
    }
}
