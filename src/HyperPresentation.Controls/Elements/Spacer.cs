// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>Empty room that takes a share of a panel's spare space, to push what follows it to the far end.</summary>
[DebuggerDisplay("Spacer {Name}")]
public sealed class Spacer : Element
{
    /// <summary>Initializes a new instance of the <see cref="Spacer"/> class, taking one share of spare room.</summary>
    public Spacer() => Grow = 1;

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        // A spacer signals nothing.
    }
}
