// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Icons;

/// <summary>One screen's hold on the icons it opened; disposing it lets go of them.</summary>
[DebuggerDisplay("IconLease: {Names.Count} icons")]
public sealed class IconLease : IDisposable
{
    /// <summary>The set the icons were opened in.</summary>
    private readonly IconSet _set;

    /// <summary>Whether the lease was let go: 1 once it was.</summary>
    private int _released;

    /// <summary>Initializes a new instance of the <see cref="IconLease"/> class.</summary>
    /// <param name="set">The set the icons were opened in.</param>
    /// <param name="names">The icons' names.</param>
    public IconLease(IconSet set, IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(set);
        ArgumentNullException.ThrowIfNull(names);
        _set = set;
        Names = names;
    }

    /// <summary>Gets the names of the icons the lease holds.</summary>
    public IReadOnlyList<string> Names { get; }

    /// <summary>Gets a value indicating whether the lease was let go.</summary>
    public bool IsReleased => Volatile.Read(ref _released) != 0;

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _released, 1) == 0)
        {
            _set.Release(Names);
        }
    }
}
