// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Layouts;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.SampleControls;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that controls of another assembly work from a layout: values, bindings, signals, layout and accessibility.</summary>
public sealed class OwnControlLayoutTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 480;

    /// <summary>The level the model gives first.</summary>
    private const int FirstLevel = 4;

    /// <summary>The level the second picker starts at.</summary>
    private const int Balance = 3;

    /// <summary>The card's padding.</summary>
    private const int Padding = 8;

    /// <summary>The highest level.</summary>
    private const int Highest = 10;

    /// <summary>The card's heading.</summary>
    private const string Heading = "Sound";

    /// <summary>Verifies the layout makes the controls, sets their values and binds them both ways.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OwnControls_TakeValuesBindingsAndSignals()
    {
        var view = new OwnControlsView();
        using var model = new OwnControlsModel();
        var levels = new List<int>();
        using var watch = model.Level.SubscribeSafe(levels.Add);
        using var bindings = view.Bind(model);
        var volume = view.Volume;
        var card = view.Card;

        model.Heading.OnNext(Heading);
        model.Level.OnNext(FirstLevel);
        Raise(volume).Click();
        Lower(view.Balance).Click();

        await Assert.That(card.Heading).IsEqualTo(Heading);
        await Assert.That(card.Children.Count).IsEqualTo(1 + 1 + 1 + 1);
        await Assert.That(card.Padding).IsEqualTo(Padding);
        await Assert.That(volume.Caption).IsEqualTo("Volume");
        await Assert.That(volume.Level).IsEqualTo(FirstLevel + (1 + 1));
        await Assert.That(levels).IsEquivalentTo([FirstLevel, FirstLevel + 1 + 1]);
        await Assert.That(view.Balance.Level).IsEqualTo(Balance - 1);
        await Assert.That(view.Balance.ToolTip).IsEqualTo("Left to right");
        await Assert.That(model.Picks).IsEquivalentTo([Balance - 1]);
    }

    /// <summary>Verifies the controls are measured, placed, drawn and read through their parts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OwnControls_AreLaidOutDrawnAndRead()
    {
        using var frame = new CpuFrame(Width, Height);
        var view = new OwnControlsView();
        using var model = new OwnControlsModel();
        using var bindings = view.Bind(model);
        model.Heading.OnNext(Heading);
        using var host = HostInput.Laid(frame, view.Content, Width, Height);
        using var readers = ElementAccessibility.Attach(host);
        HostInput.Paint(frame, host);
        var volume = view.Volume;
        var raise = Raise(volume);

        await Assert.That(volume.Bounds.Height).IsGreaterThan(0);
        await Assert.That(view.Balance.Bounds.Y).IsGreaterThan(volume.Bounds.Bottom);
        await Assert.That(raise.Bounds.X).IsGreaterThan(Lower(volume).Bounds.Right);

        HostInput.Click(host, raise.Bounds);

        await Assert.That(volume.Level).IsEqualTo(1 + 1);
        await Assert.That(HostInput.Find(readers, readers.RootId, AccessibleRole.Button)!.Name).IsEqualTo("-");
    }

    /// <summary>Verifies the control refuses nothing a layout gives, and keeps a level picked past an end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LevelPicker_KeepsItsLevelInRange()
    {
        using var picker = new LevelPicker { Level = Highest };
        var picks = new List<int>();
        using var watch = picker.LevelChanged.SubscribeSafe(picks.Add);

        picker.Pick(AtRunTime.Value(Highest + 1));
        picker.Pick(AtRunTime.Value(-1));

        await Assert.That(picks).IsEquivalentTo([0]);
        await Assert.That(picker.Level).IsEqualTo(0);
    }

    /// <summary>Gets a picker's lower button, its second part.</summary>
    /// <param name="picker">The picker.</param>
    /// <returns>The button.</returns>
    private static Button Lower(LevelPicker picker) => (Button)picker.Children[1];

    /// <summary>Gets a picker's raise button, its fourth part.</summary>
    /// <param name="picker">The picker.</param>
    /// <returns>The button.</returns>
    private static Button Raise(LevelPicker picker) => (Button)picker.Children[1 + 1 + 1];
}
