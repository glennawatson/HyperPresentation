// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Binding;

/// <summary>The values of one step of a path, made by <see cref="FollowedProperties.Then"/>.</summary>
/// <typeparam name="TOwner">The type of the objects the path so far gives.</typeparam>
/// <typeparam name="TValue">The property's type.</typeparam>
/// <param name="properties">The properties the view follows.</param>
/// <param name="owners">The objects the path so far gives.</param>
/// <param name="propertyName">The property's name.</param>
/// <param name="read">Reads the property.</param>
/// <param name="fallback">The value given while there is no object.</param>
[DebuggerDisplay("FollowedPath")]
internal sealed class FollowedPath<TOwner, TValue>(FollowedProperties properties, IObservable<TOwner?> owners, string propertyName, Func<TOwner, TValue> read, TValue fallback) : IObservable<TValue>
    where TOwner : class
{
    /// <inheritdoc/>
    public IDisposable Subscribe(IObserver<TValue> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        var value = new FollowedValue<TOwner, TValue>(properties, propertyName, read, fallback, observer);
        value.Keep(owners.Subscribe(value));
        return value;
    }
}
