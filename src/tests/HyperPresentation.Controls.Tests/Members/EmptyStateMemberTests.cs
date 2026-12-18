// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks an empty state keeps its title, message, icon and glyph as given, and that input leaves it alone.</summary>
public sealed class EmptyStateMemberTests
{
    /// <summary>The title in the example tests.</summary>
    private const string Heading = "No results";

    /// <summary>The message in the example tests.</summary>
    private const string Advice = "Try a different search.";

    /// <summary>Verifies that a new empty state has no title, message, icon name or glyph.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoTitleMessageIconOrGlyph()
    {
        using var state = new EmptyState();

        using (Assert.Multiple())
        {
            await Assert.That(state.Title).IsEmpty();
            await Assert.That(state.Message).IsEmpty();
            await Assert.That(state.IconName).IsEmpty();
            await Assert.That(state.Glyph).IsEqualTo(GlyphKind.None);
        }
    }

    /// <summary>Verifies that missing text becomes empty and text reads back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TitleAndMessage_ReadBack_AndNullBecomesEmpty()
    {
        using var state = new EmptyState { Title = Heading, Message = Advice };
        var title = state.Title;
        var message = state.Message;

        state.Title = null!;
        state.Message = null!;

        using (Assert.Multiple())
        {
            await Assert.That(title).IsEqualTo(Heading);
            await Assert.That(message).IsEqualTo(Advice);
            await Assert.That(state.Title).IsEmpty();
            await Assert.That(state.Message).IsEmpty();
        }
    }

    /// <summary>Verifies that any title, message and icon name are kept as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTitleMessageAndIconName_AreKeptAsGiven()
    {
        var cases = 0;
        Gen.Select(FuzzInputs.Text, FuzzInputs.Text, FuzzInputs.Text).Sample(
            (title, message, iconName) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var state = new EmptyState { Title = title!, Message = message!, IconName = iconName! };
                return state.Title == (title ?? string.Empty) && state.Message == (message ?? string.Empty) && state.IconName == (iconName ?? string.Empty);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input leaves the title and message alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheTitleAndMessageAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new EmptyState { Title = Heading, Message = Advice },
            static state => state.Title == Heading && state.Message == Advice)).IsTrue();
}
