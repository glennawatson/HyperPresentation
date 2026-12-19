// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Binding;

/// <summary>One binding's link to a property: it hands on the value now, on every change, and whenever the path gives another object.</summary>
/// <typeparam name="TOwner">The type of the object that has the property.</typeparam>
/// <typeparam name="TValue">The property's type.</typeparam>
/// <param name="properties">The properties the view follows.</param>
/// <param name="propertyName">The property's name.</param>
/// <param name="read">Reads the property.</param>
/// <param name="fallback">The value given while there is no object.</param>
/// <param name="observer">Takes the values.</param>
[DebuggerDisplay("FollowedValue: {PropertyName} of {_owner}")]
internal sealed class FollowedValue<TOwner, TValue>(FollowedProperties properties, string propertyName, Func<TOwner, TValue> read, TValue fallback, IObserver<TValue> observer)
    : IFollowsProperty, IObserver<TOwner?>, IDisposable
    where TOwner : class
{
    /// <summary>The path's subscription, which ends with the binding.</summary>
    private IDisposable? _path;

    /// <summary>The object that has the property now.</summary>
    private TOwner? _owner;

    /// <summary>1 once the binding has ended.</summary>
    private int _ended;

    /// <inheritdoc/>
    public string PropertyName => propertyName;

    /// <inheritdoc/>
    public void OnNext(TOwner? value)
    {
        if (Volatile.Read(ref _ended) != 0)
        {
            return;
        }

        properties.Move(this, Interlocked.Exchange(ref _owner, value), value);
        Report(value);
    }

    /// <inheritdoc/>
    public void OnError(Exception error)
    {
        if (End())
        {
            observer.OnError(error);
        }
    }

    /// <inheritdoc/>
    public void OnCompleted()
    {
        // The last object given is still shown, and its changes still count.
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _ = End();

    /// <inheritdoc/>
    public void OnChanged(object source)
    {
        if (Volatile.Read(ref _ended) == 0 && ReferenceEquals(source, Volatile.Read(ref _owner)))
        {
            Report(Volatile.Read(ref _owner));
        }
    }

    /// <summary>Keeps the path's subscription, and ends it at once when the binding ended while it was being made.</summary>
    /// <param name="path">The subscription.</param>
    internal void Keep(IDisposable path)
    {
        Volatile.Write(ref _path, path);
        if (Volatile.Read(ref _ended) != 0)
        {
            path.Dispose();
        }
    }

    /// <summary>Ends the binding.</summary>
    /// <returns><see langword="true"/> the first time.</returns>
    private bool End()
    {
        if (Interlocked.Exchange(ref _ended, 1) != 0)
        {
            return false;
        }

        Volatile.Read(ref _path)?.Dispose();
        properties.Move(this, Interlocked.Exchange(ref _owner, null), null);
        return true;
    }

    /// <summary>Reads the property and hands its value on, or the failure to read it.</summary>
    /// <param name="owner">The object, or <see langword="null"/> for the fallback.</param>
    private void Report(TOwner? owner)
    {
        TValue value;
        try
        {
            value = owner is null ? fallback : read(owner);
        }
        catch (Exception failure)
        {
            OnError(failure);
            return;
        }

        observer.OnNext(value);
    }
}
