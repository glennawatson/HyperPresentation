// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs.Imaging;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Shared;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Chooses any colour, apart from the swatches of a ColorPicker: an area that is a square or a colour wheel (see <see cref="Area"/>),
/// a bar, a bar for the alpha when <see cref="ShowAlpha"/> is set, a swatch showing the colour, and a field for its hex code. The
/// <see cref="Model"/> picks what they move: in HSV (also called HSB) a square sets saturation across and brightness down and the bar
/// sets the hue; in HSL it is lightness; a wheel puts the hue round it and the saturation out from its middle, and the bar sets the
/// brightness or lightness; in RGB the area sets red and green and the bar sets blue. The element makes these children
/// itself and lays them out, so do not add children. Arrow keys move the handle of the square or bar that has the keyboard, one step
/// at a time and ten with Shift. A drag changes <see cref="Color"/> as it goes; the hex code and the spoken values follow when the
/// drag ends or a key is used.
/// </summary>
[DebuggerDisplay("ColorEditor {Name}: {Color}")]
public sealed partial class ColorEditor : IGenerated, IComposedControl
{
    /// <summary>The width of the hex field, in characters: a hash and eight digits.</summary>
    private const int HexColumns = 9;

    /// <summary>The characters of the longest hex code: a hash and eight digits.</summary>
    private const int HexBuffer = 9;

    /// <summary>The most hex codes kept for reuse.</summary>
    private const int HexTextCapacity = 512;

    /// <summary>The alpha of a colour that is not see-through.</summary>
    private const int OpaqueAlpha = 255;

    /// <summary>The bits to move alpha up to its place in a colour.</summary>
    private const int AlphaShift = 24;

    /// <summary>Signals each colour the user chooses.</summary>
    private readonly Signal<uint> _colorChanged = new();

    /// <summary>What the square draws and takes input for; it owns the square's surface.</summary>
    private readonly ColorEditorContent _squareContent;

    /// <summary>What the bar draws and takes input for; it owns the bar's surface.</summary>
    private readonly ColorEditorContent _barContent;

    /// <summary>What the alpha bar draws and takes input for; it owns the bar's surface.</summary>
    private readonly ColorEditorContent _alphaContent;

    /// <summary>What the swatch draws.</summary>
    private readonly ColorEditorContent _previewContent;

    /// <summary>The strings of the hex codes written, so the field's text is reused.</summary>
    private readonly TextInterner _hexTexts = new(HexTextCapacity);

    /// <summary>What ends the watch on the hex field.</summary>
    private readonly IDisposable _hexWatch;

    /// <summary>The colour.</summary>
    private uint _color = ColorMath.Opaque;

    /// <summary>Whether the hex field is what is changing the colour, so its text is not written back over what the user types.</summary>
    private bool _isTyping;

    /// <summary>Initializes a new instance of the <see cref="ColorEditor"/> class.</summary>
    public ColorEditor()
    {
        _squareContent = ColorEditorContent.Of(this, ColorEditorPart.Square);
        _barContent = ColorEditorContent.Of(this, ColorEditorPart.Bar);
        _alphaContent = ColorEditorContent.Of(this, ColorEditorPart.AlphaBar);
        _previewContent = ColorEditorContent.Of(this, ColorEditorPart.Preview);
        Square = new() { Role = AccessibleRole.Slider, Content = _squareContent };
        Bar = new() { Role = AccessibleRole.Slider, Content = _barContent };
        AlphaBar = new() { Role = AccessibleRole.Slider, Content = _alphaContent, IsVisible = false };
        Preview = new() { Role = AccessibleRole.Image, Content = _previewContent, IsFocusable = false };
        HexField = new() { Columns = HexColumns, Placeholder = "Hex colour" };
        Add(Square);
        Add(Bar);
        Add(AlphaBar);
        Add(Preview);
        Add(HexField);
        _hexWatch = HexField.TextChanged.SubscribeSafe(ReadHex);
        Refresh();
    }

    /// <summary>Gets or sets the colour as ARGB. Setting it from code signals nothing.</summary>
    public uint Color
    {
        get => _color;
        set
        {
            if (value == _color)
            {
                return;
            }

            _ = Take(value);
        }
    }

    /// <summary>Gets or sets a value indicating whether the editor shows a bar for the alpha. Without it every colour the user chooses is solid.</summary>
    public bool ShowAlpha
    {
        get;
        set
        {
            if (!SetLayout(ref field, value))
            {
                return;
            }

            AlphaBar.IsVisible = value;
            Refresh();
        }
    }

    /// <summary>Gets or sets how the colour is split into what the area and bar move: HSV (HSB), HSL or RGB.</summary>
    public ColorModel Model
    {
        get;
        set
        {
            if (SetPaint(ref field, value))
            {
                ModeChanged();
            }
        }
    }

    /// <summary>Gets or sets the shape of the main area: a square, or a colour wheel. A wheel needs a hue, so the RGB model shows a square.</summary>
    public ColorArea Area
    {
        get;
        set
        {
            if (SetPaint(ref field, value))
            {
                ModeChanged();
            }
        }
    }

    /// <summary>Gets the colours the user chooses.</summary>
    public IObservable<uint> ColorChanged => _colorChanged;

    /// <summary>Gets the canvas of the main area: the square or the wheel.</summary>
    public Canvas Square { get; }

    /// <summary>Gets the canvas of the bar of the hue, or for a wheel or RGB of the third share.</summary>
    public Canvas Bar { get; }

    /// <summary>Gets the canvas of the alpha bar.</summary>
    public Canvas AlphaBar { get; }

    /// <summary>Gets the canvas of the swatch that shows the colour.</summary>
    public Canvas Preview { get; }

    /// <summary>Gets the field of the hex code.</summary>
    public TextField HexField { get; }

    /// <summary>Gets the colour's hue, saturation and value, whatever the model; it keeps the hue of a grey, which has none of its own, so moving the hue bar over black still works.</summary>
    public HsvColor Hsv { get; private set; }

    /// <summary>Gets the colour's alpha, from 0 to 255.</summary>
    public int Alpha => (int)(_color >> AlphaShift);

    /// <summary>Sets the colour as the user would, and signals when it changed. Without <see cref="ShowAlpha"/> the colour is made solid.</summary>
    /// <param name="argb">The colour as ARGB.</param>
    public void Choose(uint argb)
    {
        if (IsEnabled && Take(ShowAlpha ? argb : argb | ColorMath.Opaque))
        {
            _colorChanged.OnNext(_color);
        }
    }

    /// <summary>Sets the colour from a position in the square or a bar, as a drag or a key does, and signals when it changed.</summary>
    /// <param name="hsv">The hue, saturation and value, which are kept even when the colour that comes of them is a grey.</param>
    /// <param name="alpha">The alpha, from 0 to 255; ignored without <see cref="ShowAlpha"/>.</param>
    public void Apply(HsvColor hsv, int alpha)
    {
        if (!IsEnabled)
        {
            return;
        }

        Hsv = hsv;
        var color = HsvColors.ToArgb(hsv, ShowAlpha ? alpha : OpaqueAlpha);
        if (SetPaint(ref _color, color, nameof(Color)))
        {
            _colorChanged.OnNext(color);
            return;
        }

        // Only the hue moved, on a grey: the square changes while the colour does not.
        Invalidate(false);
    }

    /// <summary>Sets the colour from channels, as a drag or a key does in the RGB model, and signals when it changed.</summary>
    /// <param name="argb">The colour; without <see cref="ShowAlpha"/> it is made solid.</param>
    public void Apply(uint argb)
    {
        if (!IsEnabled)
        {
            return;
        }

        var color = ShowAlpha ? argb : argb | ColorMath.Opaque;
        if (!SetPaint(ref _color, color, nameof(Color)))
        {
            return;
        }

        Hsv = HsvColors.FromArgb(color, Hsv.Hue);
        _colorChanged.OnNext(color);
    }

    /// <summary>Writes the colour's hex code into its field, and its values into the names screen readers speak.</summary>
    public void Refresh()
    {
        RefreshHex();
        ElementColorEditors.Describe(this);
    }

    /// <summary>
    /// Writes the colour's hex code into its field. It is written into a reusable buffer and looked up by span, so a drag can call it
    /// on every move without allocating once the codes it passes have been seen. The names screen readers speak are left for the
    /// release of a drag or a key, so a reader is not told of every move.
    /// </summary>
    public void RefreshHex()
    {
        if (_isTyping)
        {
            return;
        }

        Span<char> buffer = stackalloc char[HexBuffer];
        HexField.Text = _hexTexts.Intern(buffer[..ElementColors.WriteHex(_color, ShowAlpha, buffer)]);
    }

    /// <summary>Takes a colour, and reads its hue, saturation and value.</summary>
    /// <param name="color">The colour.</param>
    /// <returns><see langword="true"/> when it was a change.</returns>
    private bool Take(uint color)
    {
        if (!SetPaint(ref _color, color, nameof(Color)))
        {
            return false;
        }

        Hsv = HsvColors.FromArgb(color, Hsv.Hue);
        Refresh();
        return true;
    }

    /// <summary>Has the area and bar drawn again from nothing and their names spoken for the new model or area.</summary>
    private void ModeChanged()
    {
        _squareContent.Surface.Reset();
        _barContent.Surface.Reset();
        Refresh();
    }

    /// <summary>Takes the colour typed into the hex field once it is a whole code.</summary>
    /// <param name="text">The text of the field.</param>
    private void ReadHex(string text)
    {
        if (!ElementColors.TryParseHex(text, out var argb, out var hasAlpha))
        {
            return;
        }

        _isTyping = true;
        Choose(ShowAlpha && !hasAlpha ? (argb & ~ColorMath.Opaque) | (_color & ColorMath.Opaque) : argb);
        _isTyping = false;
    }

    /// <summary>Lets go of the gradients' surfaces and completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _hexWatch.Dispose();
        _squareContent.Dispose();
        _barContent.Dispose();
        _alphaContent.Dispose();
        _previewContent.Dispose();

        _colorChanged.CompleteAndDispose();
    }
}
