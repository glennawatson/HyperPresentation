// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A score out of a few stars, such as a review. A click or the arrow keys choose the stars; choosing the current score again
/// clears it, so a score can go back to none.
/// </summary>
[DebuggerDisplay("Rating {Name}: {Value} of {Maximum}")]
public sealed partial class Rating : IGenerated
{
    /// <summary>The most stars a rating shows.</summary>
    /// <remarks>Internal: a public constant is copied into callers.</remarks>
    internal const int MostStars = 10;

    /// <summary>The stars a rating shows unless told otherwise.</summary>
    private const int DefaultStars = 5;

    /// <summary>Signals each score the user chooses.</summary>
    private readonly Signal<int> _valueChanged = new();

    /// <summary>The score, from 0 to <see cref="Maximum"/>.</summary>
    private int _value;

    /// <summary>Gets or sets the number of stars, from 1 to 10.</summary>
    [Range(1, MostStars)]
    public int Maximum
    {
        get;
        set
        {
            if (SetLayout(ref field, Math.Clamp(value, 1, MostStars)))
            {
                _ = SetValue(ref _value, Math.Min(_value, field), nameof(Value));
            }
        }
    } = DefaultStars;

    /// <summary>Gets or sets the score, kept from 0 to <see cref="Maximum"/>. Setting it from code signals nothing.</summary>
    [Range(0, int.MaxValue)]
    public int Value
    {
        get => _value;
        set => SetPaint(ref _value, Math.Clamp(value, 0, Maximum));
    }

    /// <summary>Gets or sets what is rated, for screen readers, such as "Your rating".</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the score is only shown, so the user cannot change it.</summary>
    public bool IsReadOnly
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets the scores the user chooses.</summary>
    public IObservable<int> ValueChanged => _valueChanged;

    /// <summary>Gets or sets the star under the pointer, from 1, or 0 for none.</summary>
    [System.ComponentModel.Browsable(false)]
    public int HoverStar { get; set; }

    /// <summary>Chooses a score as the user would, and signals. Choosing the current score clears it.</summary>
    /// <param name="stars">The score, from 0 to <see cref="Maximum"/>.</param>
    public void Choose(int stars)
    {
        if (!IsEnabled || IsReadOnly)
        {
            return;
        }

        var chosen = Math.Clamp(stars, 0, Maximum);
        Change(chosen == _value && chosen > 0 ? 0 : chosen);
    }

    /// <summary>Sets the score as the user would, and signals when it changed.</summary>
    /// <param name="stars">The score, from 0 to <see cref="Maximum"/>.</param>
    public void Change(int stars)
    {
        if (!IsEnabled || IsReadOnly || !SetPaint(ref _value, Math.Clamp(stars, 0, Maximum), nameof(Value)))
        {
            return;
        }

        _valueChanged.OnNext(_value);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _valueChanged.CompleteAndDispose();
}
