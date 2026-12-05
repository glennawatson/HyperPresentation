// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperUI.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperUI.Controls.Elements;

/// <summary>A heading that shows or hides the controls under it, as a disclosure group does on macOS and an expander does on Windows and KDE.</summary>
[DebuggerDisplay("Expander {Name}: {Header} {IsExpanded}")]
public sealed class Expander : Panel
{
    /// <summary>Signals each change the user makes.</summary>
    private readonly Signal<bool> _expandedChanged = new();

    /// <summary>Initializes a new instance of the <see cref="Expander"/> class.</summary>
    public Expander()
        : base(Orientation.Vertical)
    {
    }

    /// <summary>Gets or sets the heading the user clicks.</summary>
    public string Header
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the controls under the heading show. Setting it from code signals nothing.</summary>
    [UserChanges(nameof(ExpandedChanged))]
    public bool IsExpanded
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets the changes the user makes, with the new value.</summary>
    public IObservable<bool> ExpandedChanged => _expandedChanged;

    /// <summary>Opens or closes the expander as the user would, and signals.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Toggle() => Expand(!IsExpanded);

    /// <summary>Opens or closes the expander as the user would, and signals when that changes it.</summary>
    /// <param name="expanded">Whether to open it.</param>
    public void Expand(bool expanded)
    {
        if (!IsEnabled || expanded == IsExpanded)
        {
            return;
        }

        IsExpanded = expanded;
        _expandedChanged.OnNext(expanded);
        if (expanded && Parent is Accordion accordion)
        {
            accordion.CloseOthers(this);
        }
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        _expandedChanged.OnCompleted();
        _expandedChanged.Dispose();
    }
}
