// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks what a reader is told about feedback elements, the level a meter shows and how icons are drawn.</summary>
public sealed class ElementFeedbackTests
{
    /// <summary>The critical level of the meters.</summary>
    private const double Critical = 90;

    /// <summary>The top of the meters' scale.</summary>
    private const double Full = 100;

    /// <summary>Half of a full ring.</summary>
    private const double Half = 0.5;

    /// <summary>The warning level of the meters.</summary>
    private const double Warning = 60;

    /// <summary>Verifies the role, name and value each kind of feedback element gives a reader.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RoleNameAndValue_FollowTheKind()
    {
        var ring = new ProgressRing { Text = "Loading", Value = Half };
        var meter = new Meter { Text = "Disk", Value = 1, Maximum = Warning };
        var badge = new Badge { Text = "New" };
        var icon = new Icon { Description = "Warning sign" };
        var empty = new EmptyState { Title = "Nothing here" };
        var detailed = new EmptyState { Title = "Nothing", Message = "Add a file" };
        var other = new Label();

        await Assert.That(ElementFeedback.RoleOf(ring)).IsEqualTo(AccessibleRole.ProgressBar);
        await Assert.That(ElementFeedback.RoleOf(meter)).IsEqualTo(AccessibleRole.ProgressBar);
        await Assert.That(ElementFeedback.RoleOf(badge)).IsEqualTo(AccessibleRole.Label);
        await Assert.That(ElementFeedback.RoleOf(empty)).IsEqualTo(AccessibleRole.Label);
        await Assert.That(ElementFeedback.RoleOf(icon)).IsEqualTo(AccessibleRole.Image);
        await Assert.That(ElementFeedback.RoleOf(other)).IsNull();
        await Assert.That(ElementFeedback.NameOf(ring)).IsEqualTo("Loading");
        await Assert.That(ElementFeedback.NameOf(meter)).IsEqualTo("Disk");
        await Assert.That(ElementFeedback.NameOf(badge)).IsEqualTo("New");
        await Assert.That(ElementFeedback.NameOf(icon)).IsEqualTo("Warning sign");
        await Assert.That(ElementFeedback.NameOf(empty)).IsEqualTo("Nothing here");
        await Assert.That(ElementFeedback.NameOf(detailed)).IsEqualTo("Nothing. Add a file");
        await Assert.That(ElementFeedback.NameOf(other)).IsNull();
        await Assert.That(ElementFeedback.ValueOf(ring)).IsEqualTo(Half);
        await Assert.That(ElementFeedback.ValueOf(meter)).IsNotNull();
        await Assert.That(ElementFeedback.ValueOf(other)).IsNull();
    }

    /// <summary>Verifies a meter shows success, warning and error as its value rises.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LevelOf_RisesWithTheValue()
    {
        var meter = new Meter { Maximum = Full, Warning = Warning, Critical = Critical };

        meter.Value = 1;
        var low = ElementFeedback.LevelOf(meter);
        meter.Value = Warning;
        var middle = ElementFeedback.LevelOf(meter);
        meter.Value = Critical;
        var high = ElementFeedback.LevelOf(meter);

        await Assert.That(low).IsEqualTo(InfoKind.Success);
        await Assert.That(middle).IsEqualTo(InfoKind.Warning);
        await Assert.That(high).IsEqualTo(InfoKind.Error);
    }

    /// <summary>Verifies that icons draw large, small, disabled and without a glyph.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Icons_DrawInEachState()
    {
        var column = new Column();
        var small = new Icon { Glyph = GlyphKind.Check };
        var large = new Icon { Glyph = GlyphKind.Check, IsLarge = true };
        var disabled = new Icon { Glyph = GlyphKind.Close, IsEnabled = false };
        var none = new Icon { Glyph = GlyphKind.None };
        column.Add(small);
        column.Add(large);
        column.Add(disabled);
        column.Add(none);
        using var driver = new ElementDriver(column);

        driver.Paint();

        await Assert.That(large.Bounds.Width).IsGreaterThan(small.Bounds.Width);
    }
}
