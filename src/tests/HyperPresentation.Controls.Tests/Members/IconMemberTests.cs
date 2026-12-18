// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks an icon keeps the name, glyph, size and description it is given.</summary>
public sealed class IconMemberTests
{
    /// <summary>The icon name in the example tests.</summary>
    private const string FolderName = "folder-open";

    /// <summary>Verifies that a new icon has no name, no glyph, is small, and has no description.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoNameGlyphOrDescription()
    {
        using var icon = new Icon();

        using (Assert.Multiple())
        {
            await Assert.That(icon.IconName).IsEmpty();
            await Assert.That(icon.Glyph).IsEqualTo(GlyphKind.None);
            await Assert.That(icon.IsLarge).IsFalse();
            await Assert.That(icon.Description).IsEmpty();
        }
    }

    /// <summary>Verifies that the settings read back, and missing text becomes empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Settings_ReadBack_AndNullTextBecomesEmpty()
    {
        using var icon = new Icon { IconName = FolderName, Description = "Open folder", IsLarge = true };
        var name = icon.IconName;

        icon.IconName = null!;
        icon.Description = null!;

        using (Assert.Multiple())
        {
            await Assert.That(name).IsEqualTo(FolderName);
            await Assert.That(icon.IsLarge).IsTrue();
            await Assert.That(icon.IconName).IsEmpty();
            await Assert.That(icon.Description).IsEmpty();
        }
    }

    /// <summary>Verifies that any name, description and glyph are kept as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNameDescriptionAndGlyph_AreKeptAsGiven()
    {
        var cases = 0;
        Gen.Select(FuzzInputs.Text, FuzzInputs.Text, Gen.Enum<GlyphKind>()).Sample(
            (name, description, glyph) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var icon = new Icon { IconName = name!, Description = description!, Glyph = glyph };
                return icon.IconName == (name ?? string.Empty) && icon.Description == (description ?? string.Empty) && icon.Glyph == glyph;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input leaves the icon's settings alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheSettingsAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Icon { IconName = FolderName, Glyph = GlyphKind.Check },
            static icon => icon.IconName == FolderName && icon.Glyph == GlyphKind.Check)).IsTrue();
}
