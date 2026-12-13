// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A set of named colour swatches to choose one from, as a radio set: a click or the arrow keys choose at once. The default set is
/// twelve muted colours that sit well together; an app gives its own with <see cref="Colors"/> and <see cref="ColorNames"/>.
/// </summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("ColorPicker {Name}: {SelectedColor}")]
public sealed partial class ColorPicker
{
    /// <summary>The swatches in a row when none are asked for.</summary>
    private const int DefaultColumns = 6;

    /// <summary>Signals each colour the user chooses.</summary>
    private readonly Signal<uint> _colorChanged = new();

    /// <summary>Gets the default colours, as ARGB.</summary>
    public static IReadOnlyList<uint> CalmColors { get; } =
    [
        0xFF5B6B7F, 0xFF3D6FB6, 0xFF2F8C8C, 0xFF4E8A4E, 0xFF8A8A3D, 0xFFC2A26B,
        0xFFD08A2E, 0xFFB85C38, 0xFFB5566E, 0xFF7E5A9B, 0xFF8C8C8C, 0xFF3A3A3A,
    ];

    /// <summary>Gets the default colours' names.</summary>
    public static IReadOnlyList<string> CalmColorNames { get; } =
    [
        "Slate", "Blue", "Teal", "Green", "Olive", "Sand", "Amber", "Rust", "Rose", "Plum", "Grey", "Charcoal",
    ];

    /// <summary>Gets or sets the colours offered, as ARGB.</summary>
    public IReadOnlyList<uint> Colors
    {
        get;
        set => SetLayout(ref field, value ?? []);
    } = CalmColors;

    /// <summary>Gets or sets the colours' names, which screen readers speak, in the same order.</summary>
    [DisplayText]
    public IReadOnlyList<string> ColorNames
    {
        get;
        set => SetPaint(ref field, value ?? []);
    } = CalmColorNames;

    /// <summary>Gets or sets the number of swatches in a row.</summary>
    public int Columns
    {
        get;
        set => SetLayout(ref field, Math.Max(1, value));
    } = DefaultColumns;

    /// <summary>Gets or sets the chosen colour, as ARGB; zero for none. Setting it from code signals nothing.</summary>
    [UserChanges(nameof(ColorChanged))]
    public uint SelectedColor
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets the colours the user chooses.</summary>
    public IObservable<uint> ColorChanged => _colorChanged;

    /// <summary>Gets the chosen colour's place in the set, or -1.</summary>
    internal int SelectedIndex
    {
        get
        {
            for (var i = 0; i < Colors.Count; i++)
            {
                if (Colors[i] == SelectedColor)
                {
                    return i;
                }
            }

            return -1;
        }
    }

    /// <summary>Gets or sets the swatch under the pointer, or -1.</summary>
    internal int HoverSwatch { get; set; } = -1;

    /// <summary>Chooses the colour at a place in the set as the user would, and signals.</summary>
    /// <param name="index">The colour's place.</param>
    public void Choose(int index)
    {
        if (!IsEnabled || index < 0 || index >= Colors.Count || Colors[index] == SelectedColor)
        {
            return;
        }

        SelectedColor = Colors[index];
        _colorChanged.OnNext(SelectedColor);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _colorChanged.OnCompleted();
        _colorChanged.Dispose();
    }
}
