// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using HyperPresentation.Shared;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A set of named colour swatches to choose one from, as a radio set: a click or the arrow keys choose at once. The default set is
/// twelve muted colours that sit well together; an app gives its own with <see cref="Colors"/> and <see cref="ColorNames"/>.
/// </summary>
[DebuggerDisplay("ColorPicker {Name}: {SelectedColor}")]
public sealed partial class ColorPicker : IKeyboardElement, IGenerated
{
    /// <summary>The swatches in a row when none are asked for.</summary>
    private const int DefaultColumns = 6;

    /// <summary>Signals each colour the user chooses.</summary>
    private readonly Signal<uint> _colorChanged = new();

    /// <summary>What ends the watch on the custom colour's editor, once it is made.</summary>
    private IDisposable? _customWatch;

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
    [System.ComponentModel.Localizable(true)]
    public IReadOnlyList<string> ColorNames
    {
        get;
        set => SetPaint(ref field, value ?? []);
    } = CalmColorNames;

    /// <summary>Gets or sets the number of swatches in a row.</summary>
    [Range(1, int.MaxValue)]
    public int Columns
    {
        get;
        set => SetLayout(ref field, Math.Max(1, value));
    } = DefaultColumns;

    /// <summary>Gets or sets the chosen colour, as ARGB; zero for none. Setting it from code signals nothing.</summary>
    public uint SelectedColor
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether a last swatch, marked with a plus, opens a <see cref="ColorEditor"/> to choose any
    /// colour. A colour chosen there that is not in <see cref="Colors"/> shows on that swatch. Enter or Space opens it too.
    /// </summary>
    public bool AllowCustom
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets the colours the user chooses.</summary>
    public IObservable<uint> SelectedColorChanged => _colorChanged;

    /// <summary>Gets the chosen colour's place in the set, or -1.</summary>
    [Range(-1, int.MaxValue)]
    public int SelectedIndex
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

    /// <summary>Gets the swatch under the pointer, or -1.</summary>
    public int HoverSwatch { get; internal set; } = -1;

    /// <summary>Gets the number of swatches shown: every colour, and the one that opens the editor when it is allowed.</summary>
    public int SwatchCount => Colors.Count + (AllowCustom ? 1 : 0);

    /// <summary>Gets the editor of a custom colour, made the first time it is asked for.</summary>
    public ColorEditor CustomEditor => field ??= MakeCustomEditor();

    /// <summary>Gets the popover the custom colour's editor opens in, or <see langword="null"/> before the editor is first made.</summary>
    public Popover? CustomPopover { get; private set; }

    /// <summary>Chooses the colour at a place in the set as the user would, and signals.</summary>
    /// <param name="index">The colour's place.</param>
    public void Choose(int index)
    {
        if (index >= 0 && index < Colors.Count)
        {
            Pick(Colors[index]);
        }
    }

    /// <summary>Chooses a colour as the user would, and signals when it is a change.</summary>
    /// <param name="argb">The colour as ARGB.</param>
    public void Pick(uint argb)
    {
        if (!IsEnabled || argb == SelectedColor)
        {
            return;
        }

        SelectedColor = argb;
        _colorChanged.OnNext(argb);
    }

    /// <summary>Makes the editor of a custom colour and the popover that holds it, and has the editor's choices become the picker's.</summary>
    /// <returns>The editor.</returns>
    private ColorEditor MakeCustomEditor()
    {
        var editor = new ColorEditor();
        var popover = new Popover();
        popover.Add(editor);
        CustomPopover = popover;
        _customWatch = editor.ColorChanged.SubscribeSafe(Pick);
        return editor;
    }

    /// <summary>Lets go of the custom colour's editor and completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _customWatch?.Dispose();
        CustomPopover?.Dispose();
        _colorChanged.CompleteAndDispose();
    }
}
