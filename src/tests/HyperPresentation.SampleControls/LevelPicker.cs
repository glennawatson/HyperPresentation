// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.SampleControls;

/// <summary>A level from 0 to 10 with a button to lower it and one to raise it: a leaf control built from built-in ones.</summary>
[DebuggerDisplay("LevelPicker {Name}: {Level}")]
public sealed partial class LevelPicker : IGenerated, IHorizontal, IComposedControl
{
    /// <summary>The highest level.</summary>
    private const int Highest = 10;

    /// <summary>Signals each level the user picks.</summary>
    private readonly Signal<int> _levelChanged = new();

    /// <summary>The caption.</summary>
    private readonly Label _caption = new();

    /// <summary>The button that lowers the level.</summary>
    private readonly Button _lower = new() { Text = "-" };

    /// <summary>The level drawn as a bar.</summary>
    private readonly Meter _meter = new() { Maximum = Highest, Grow = 1 };

    /// <summary>The button that raises the level.</summary>
    private readonly Button _raise = new() { Text = "+" };

    /// <summary>The watch on the lower button.</summary>
    private readonly IDisposable _lowerWatch;

    /// <summary>The watch on the raise button.</summary>
    private readonly IDisposable _raiseWatch;

    /// <summary>Initializes a new instance of the <see cref="LevelPicker"/> class.</summary>
    public LevelPicker()
    {
        Add(_caption);
        Add(_lower);
        Add(_meter);
        Add(_raise);
        _lowerWatch = _lower.Clicked.SubscribeSafe(_ => Pick(Level - Step));
        _raiseWatch = _raise.Clicked.SubscribeSafe(_ => Pick(Level + Step));
    }

    /// <summary>Gets or sets what the level is of.</summary>
    [Required]
    [Localizable(true)]
    public string Caption
    {
        get => _caption.Text;
        set => _caption.Text = value;
    }

    /// <summary>Gets or sets the level, kept from 0 to 10. Setting it from code signals nothing.</summary>
    [Range(0, Highest)]
    public int Level
    {
        get => (int)_meter.Value;
        set => _meter.Value = Math.Clamp(value, 0, Highest);
    }

    /// <summary>Gets or sets how far one press moves the level.</summary>
    [Display(Name = "Step", Description = "A press moves this far.")]
    [AllowedValues(1, 2, 5)]
    public int Step { get; set; } = 1;

    /// <summary>Gets the levels the user picks.</summary>
    public IObservable<int> LevelChanged => _levelChanged;

    /// <summary>Picks a level as the user would: moves to it and signals when it moved.</summary>
    /// <param name="level">The level; one outside 0 to 10 is kept within them.</param>
    public void Pick([Range(0, Highest)] int level)
    {
        var before = Level;
        Level = level;
        if (Level == before)
        {
            return;
        }

        _levelChanged.OnNext(Level);
    }

    /// <summary>Completes the signal once the control is disposed.</summary>
    private void Release()
    {
        _lowerWatch.Dispose();
        _raiseWatch.Dispose();
        _levelChanged.OnCompleted();
        _levelChanged.Dispose();
    }
}
