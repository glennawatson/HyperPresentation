// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;

namespace HyperPresentation.Controls.Binding;

/// <summary>One subscriber's link to a property: it reports the value now and on every change until disposed.</summary>
/// <typeparam name="TSource">The object's type.</typeparam>
/// <typeparam name="TValue">The property's type.</typeparam>
[DebuggerDisplay("PropertySubscription: {PropertyName}")]
public sealed class PropertySubscription<TSource, TValue> : IDisposable
    where TSource : class
{
    /// <summary>The subscriber.</summary>
    private readonly IObserver<TValue> _observer;

    /// <summary>Reads the property.</summary>
    private readonly Func<TSource, TValue> _read;

    /// <summary>The object's change reports, or <see langword="null"/> when it makes none or the link has ended.</summary>
    private INotifyPropertyChanged? _notifier;

    /// <summary>Initializes a new instance of the <see cref="PropertySubscription{TSource, TValue}"/> class.</summary>
    /// <param name="source">The object.</param>
    /// <param name="propertyName">The property's name.</param>
    /// <param name="observer">The subscriber.</param>
    /// <param name="read">Reads the property.</param>
    public PropertySubscription(TSource source, [StringLength(int.MaxValue, MinimumLength = 1)] string propertyName, IObserver<TValue> observer, Func<TSource, TValue> read)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrEmpty(propertyName);
        ArgumentNullException.ThrowIfNull(observer);
        ArgumentNullException.ThrowIfNull(read);
        Source = source;
        PropertyName = propertyName;
        _observer = observer;
        _read = read;
    }

    /// <summary>Gets the object.</summary>
    public TSource Source { get; }

    /// <summary>Gets the property's name.</summary>
    public string PropertyName { get; }

    /// <summary>Gets a value indicating whether the link follows change reports.</summary>
    public bool IsFollowing => Volatile.Read(ref _notifier) is not null;

    /// <summary>Reports the current value and starts following changes.</summary>
    public void Start()
    {
        if (Source is INotifyPropertyChanged notifier)
        {
            Volatile.Write(ref _notifier, notifier);
            notifier.PropertyChanged += OnChanged;
        }

        Report();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _notifier, null) is { } notifier)
        {
            notifier.PropertyChanged -= OnChanged;
        }
    }

    /// <summary>Reports the value again when a change covers the property.</summary>
    /// <param name="sender">The object.</param>
    /// <param name="args">What changed.</param>
    public void OnChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (IsFollowing && PropertyChanges.Covers(args.PropertyName, PropertyName))
        {
            Report();
        }
    }

    /// <summary>Reads the property and hands its value on, or the failure to read it.</summary>
    private void Report()
    {
        TValue value;
        try
        {
            value = _read(Source);
        }
        catch (Exception failure)
        {
            Dispose();
            _observer.OnError(failure);
            return;
        }

        _observer.OnNext(value);
    }
}
