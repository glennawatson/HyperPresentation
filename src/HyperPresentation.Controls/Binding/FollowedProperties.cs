// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Follows the properties one view is bound to, for the code a JSON layout generates. Each <c>Bind</c> makes one and makes its
/// bindings through it, so an object is listened to once however many of the view's bindings read it.
/// </summary>
/// <example>
/// <code>
/// var properties = new FollowedProperties();
/// var tab = properties.Observe(main, nameof(Main.SelectedTab), static m => m.SelectedTab);
/// using var title = properties.Then(tab, nameof(Tab.Title), static t => t.Title, "").Subscribe(value => label.Text = value);
/// </code>
/// </example>
[DebuggerDisplay("FollowedProperties: {_objects.Count} objects")]
public sealed class FollowedProperties
{
    /// <summary>The objects followed now; also the lock on itself. A view is bound to a few, so they are searched in order.</summary>
    private readonly List<FollowedObject> _objects = [];

    /// <summary>Observes one property of an object.</summary>
    /// <typeparam name="TSource">The object's type.</typeparam>
    /// <typeparam name="TValue">The property's type.</typeparam>
    /// <param name="source">The object. One that does not implement <see cref="INotifyPropertyChanged"/> gives its value once.</param>
    /// <param name="propertyName">The property's name, as <see cref="PropertyChangedEventArgs.PropertyName"/> reports it.</param>
    /// <param name="read">Reads the property; pass a <see langword="static"/> lambda.</param>
    /// <returns>The values: the current one on subscribing, then one for each change the object reports.</returns>
    public IObservable<TValue> Observe<TSource, TValue>(TSource source, [StringLength(int.MaxValue, MinimumLength = 1)] string propertyName, Func<TSource, TValue> read)
        where TSource : class
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrEmpty(propertyName);
        ArgumentNullException.ThrowIfNull(read);
        return new FollowedValues<TSource, TValue>(this, source, propertyName, read);
    }

    /// <summary>Observes one more property of a path, on the objects the path so far gives.</summary>
    /// <typeparam name="TOwner">The type of the objects the path so far gives.</typeparam>
    /// <typeparam name="TValue">The property's type.</typeparam>
    /// <param name="owners">The objects the path so far gives.</param>
    /// <param name="propertyName">The property's name.</param>
    /// <param name="read">Reads the property; pass a <see langword="static"/> lambda.</param>
    /// <param name="fallback">The value given while the path so far gives <see langword="null"/>.</param>
    /// <returns>The property's values, from the latest object only.</returns>
    public IObservable<TValue> Then<TOwner, TValue>(IObservable<TOwner?> owners, [StringLength(int.MaxValue, MinimumLength = 1)] string propertyName, Func<TOwner, TValue> read, TValue fallback)
        where TOwner : class
    {
        ArgumentNullException.ThrowIfNull(owners);
        ArgumentException.ThrowIfNullOrEmpty(propertyName);
        ArgumentNullException.ThrowIfNull(read);
        return new FollowedPath<TOwner, TValue>(this, owners, propertyName, read, fallback);
    }

    /// <summary>Moves a binding from the object it read to the one it reads now.</summary>
    /// <param name="follower">The binding.</param>
    /// <param name="from">The object it read, or <see langword="null"/>.</param>
    /// <param name="to">The object it reads now, or <see langword="null"/>.</param>
    internal void Move(IFollowsProperty follower, object? from, object? to)
    {
        if (ReferenceEquals(from, to))
        {
            return;
        }

        lock (_objects)
        {
            if (from is not null && IndexOf(from) is var left and >= 0 && _objects[left].Remove(follower))
            {
                _objects.RemoveAt(left);
            }

            if (to is not INotifyPropertyChanged source)
            {
                return;
            }

            var at = IndexOf(to);
            if (at < 0)
            {
                at = _objects.Count;
                _objects.Add(new(source));
            }

            _objects[at].Add(follower);
        }
    }

    /// <summary>Finds an object among those followed.</summary>
    /// <param name="source">The object.</param>
    /// <returns>Its place, or -1.</returns>
    private int IndexOf(object source)
    {
        for (var i = 0; i < _objects.Count; i++)
        {
            if (_objects[i].Follows(source))
            {
                return i;
            }
        }

        return -1;
    }
}
