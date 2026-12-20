// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>An editor made by a function.</summary>
/// <typeparam name="TValue">The type of the values it edits.</typeparam>
[DebuggerDisplay("MadePropertyEditor: {_create}")]
public sealed class MadePropertyEditor<TValue> : IPropertyEditor<TValue>
{
    /// <summary>Makes the editor.</summary>
    private readonly Func<PropertySlot<TValue>, IElement> _create;

    /// <summary>Initializes a new instance of the <see cref="MadePropertyEditor{TValue}"/> class.</summary>
    /// <param name="create">Makes the editor for one property.</param>
    public MadePropertyEditor(Func<PropertySlot<TValue>, IElement> create)
    {
        ArgumentNullException.ThrowIfNull(create);
        _create = create;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IElement Create(PropertySlot<TValue> slot) => _create(slot);
}
