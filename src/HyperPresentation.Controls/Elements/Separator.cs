// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A thin line that parts groups of controls, across a column or down a row.</summary>
[DebuggerDisplay("Separator {Name}")]
public sealed class Separator : Element
{
    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        // A separator signals nothing.
    }
}
