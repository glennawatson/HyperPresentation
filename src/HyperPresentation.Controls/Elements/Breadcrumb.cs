// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// The trail of places above the one the user is in, outermost first, such as folders or chapters: each earlier place is a link back,
/// a chevron parts them, and the place the user is in ends the trail in strong text. Left and Right move between the places, Enter
/// goes to one.
/// </summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("Breadcrumb {Name}: {Items.Count} places")]
public sealed partial class Breadcrumb
{
    /// <summary>Signals each place the user goes back to.</summary>
    private readonly Signal<int> _activated = new();

    /// <summary>Gets or sets the places, outermost first; the last is where the user is.</summary>
    [DisplayText]
    public IReadOnlyList<string> Items
    {
        get;
        set
        {
            if (SetLayout(ref field, value ?? []))
            {
                FocusCrumb = Math.Max(0, field.Count - (1 + 1));
            }
        }
    } = [];

    /// <summary>Gets the places the user goes back to, by their place in <see cref="Items"/>.</summary>
    public IObservable<int> Activated => _activated;

    /// <summary>Gets or sets the place under the pointer, or -1.</summary>
    internal int HoverCrumb { get; set; } = -1;

    /// <summary>Gets or sets the place the keyboard is on.</summary>
    internal int FocusCrumb { get; set; }

    /// <summary>Goes back to a place as the user would, and signals. The place the user is in already is not a link.</summary>
    /// <param name="index">The place.</param>
    public void Activate(int index)
    {
        if (!IsEnabled || index < 0 || index >= Items.Count - 1)
        {
            return;
        }

        _activated.OnNext(index);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _activated.OnCompleted();
        _activated.Dispose();
    }
}
