// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>What the view of an app's own controls binds to.</summary>
public sealed class OwnControlsModel : IDisposable
{
    /// <summary>Gets the card's heading.</summary>
    public Signal<string> Heading { get; } = new();

    /// <summary>Gets the volume, which the picker reads and writes.</summary>
    public Signal<int> Level { get; } = new();

    /// <summary>Gets the levels the user picked on the second picker.</summary>
    public List<int> Picks { get; } = [];

    /// <summary>Records a level the user picked.</summary>
    /// <param name="level">The level.</param>
    public void Picked(int level) => Picks.Add(level);

    /// <inheritdoc/>
    public void Dispose()
    {
        Heading.Dispose();
        Level.Dispose();
    }
}
