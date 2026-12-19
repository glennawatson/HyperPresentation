// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// One object a view's bindings follow. It listens to the object once for all of them. An event copies its whole list of handlers
/// each time one is added or removed, so a handler for each binding would make showing and leaving a view cost the square of its bindings.
/// </summary>
[DebuggerDisplay("FollowedObject: {_followers.Count} followers of {_source}")]
internal sealed class FollowedObject
{
    /// <summary>The object.</summary>
    private readonly INotifyPropertyChanged _source;

    /// <summary>The bindings, in the order they came; also the lock on itself.</summary>
    private readonly List<NamedFollower> _followers = [];

    /// <summary>Initializes a new instance of the <see cref="FollowedObject"/> class.</summary>
    /// <param name="source">The object.</param>
    internal FollowedObject(INotifyPropertyChanged source) => _source = source;

    /// <summary>Gets whether this follows an object.</summary>
    /// <param name="source">The object.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool Follows(object source) => ReferenceEquals(_source, source);

    /// <summary>Adds a binding, and starts listening with the first.</summary>
    /// <param name="follower">The binding.</param>
    internal void Add(IFollowsProperty follower)
    {
        bool first;
        lock (_followers)
        {
            first = _followers.Count == 0;
            _followers.Add(new(follower.PropertyName, follower));
        }

        if (first)
        {
            _source.PropertyChanged += OnChanged;
        }
    }

    /// <summary>Removes a binding, and stops listening with the last.</summary>
    /// <param name="follower">The binding.</param>
    /// <returns><see langword="true"/> when no binding is left.</returns>
    internal bool Remove(IFollowsProperty follower)
    {
        lock (_followers)
        {
            _ = _followers.Remove(new(follower.PropertyName, follower));
            if (_followers.Count > 0)
            {
                return false;
            }
        }

        _source.PropertyChanged -= OnChanged;
        return true;
    }

    /// <summary>Tells the bindings of a property that it changed. The bindings as they were when the report came are told, outside the lock, so a binding may add or remove others.</summary>
    /// <param name="sender">The object.</param>
    /// <param name="args">What changed.</param>
    private void OnChanged(object? sender, PropertyChangedEventArgs args)
    {
        IFollowsProperty[] told;
        var count = 0;
        lock (_followers)
        {
            told = ArrayPool<IFollowsProperty>.Shared.Rent(_followers.Count);
            foreach (var (name, follower) in CollectionsMarshal.AsSpan(_followers))
            {
                if (!PropertyChanges.Covers(args.PropertyName, name))
                {
                    continue;
                }

                told[count] = follower;
                count++;
            }
        }

        try
        {
            for (var i = 0; i < count; i++)
            {
                told[i].OnChanged(_source);
            }
        }
        finally
        {
            ArrayPool<IFollowsProperty>.Shared.Return(told, true);
        }
    }
}
