// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Shows where the user is in a task of several steps, as a wizard's step list does: each step numbered with its name under it, the
/// steps done ticked, and a line joining them. The user can go back to a step done; with <see cref="IsLinear"/> off, to any step.
/// </summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("StepIndicator {Name}: step {Current} of {Steps.Count}")]
public sealed partial class StepIndicator
{
    /// <summary>The most steps shown.</summary>
    internal const int MostSteps = Painting.StepIndicatorPainter.MostSteps;

    /// <summary>Signals each step the user goes to.</summary>
    private readonly Signal<int> _currentChanged = new();

    /// <summary>Gets or sets the names of the steps, in order; at most twenty are shown.</summary>
    [DisplayText]
    public IReadOnlyList<string> Steps
    {
        get;
        set => SetLayout(ref field, value ?? []);
    } = [];

    /// <summary>Gets or sets the step the user is on, from 0; the number of steps once every step is done. Setting it from code signals nothing.</summary>
    [UserChanges(nameof(CurrentChanged))]
    public int Current
    {
        get;
        set => SetPaint(ref field, Math.Max(0, value));
    }

    /// <summary>Gets or sets a value indicating whether the user can go back only to steps done; off lets them go to any step.</summary>
    public bool IsLinear
    {
        get;
        set => SetPaint(ref field, value);
    } = true;

    /// <summary>Gets the steps the user goes to.</summary>
    public IObservable<int> CurrentChanged => _currentChanged;

    /// <summary>Gets or sets the step under the pointer, or -1.</summary>
    internal int HoverStep { get; set; } = -1;

    /// <summary>Gets the text of the step numbers, kept so frames make no strings.</summary>
    internal Painting.NumberTexts StepTexts { get; } = new(MostSteps);

    /// <summary>Gets the number of steps shown.</summary>
    internal int Shown => Math.Min(Steps.Count, MostSteps);

    /// <summary>Gets whether the user can go to a step: a step shown other than the current one, done or, when not linear, any.</summary>
    /// <param name="step">The step.</param>
    /// <returns><see langword="true"/> when they can.</returns>
    public bool CanGoTo(int step) => IsEnabled && step >= 0 && step < Shown && step != Current && (!IsLinear || step < Current);

    /// <summary>Goes to a step as the user would, when they can, and signals it.</summary>
    /// <param name="step">The step.</param>
    public void GoTo(int step)
    {
        if (!CanGoTo(step))
        {
            return;
        }

        Current = step;
        _currentChanged.OnNext(step);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _currentChanged.OnCompleted();
        _currentChanged.Dispose();
    }
}
