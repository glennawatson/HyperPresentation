// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a tab page keeps its header and whether it can be closed, and holds its content in order.</summary>
public sealed class TabPageMemberTests
{
    /// <summary>The header in the example tests.</summary>
    private const string Settings = "Settings";

    /// <summary>Verifies that a new page has no header and cannot be closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoHeaderAndCannotBeClosed()
    {
        using var page = new TabPage();

        using (Assert.Multiple())
        {
            await Assert.That(page.Header).IsEmpty();
            await Assert.That(page.IsClosable).IsFalse();
        }
    }

    /// <summary>Verifies that the header reads back and a missing header becomes empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Header_ReadsBack_AndNullBecomesEmpty()
    {
        using var page = new TabPage { Header = Settings, IsClosable = true };
        var header = page.Header;

        page.Header = null!;

        using (Assert.Multiple())
        {
            await Assert.That(header).IsEqualTo(Settings);
            await Assert.That(page.Header).IsEmpty();
            await Assert.That(page.IsClosable).IsTrue();
        }
    }

    /// <summary>Verifies that any header is kept as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyHeader_IsKeptAsGiven()
    {
        var cases = 0;
        FuzzInputs.Text.Sample(
            header =>
            {
                _ = Interlocked.Increment(ref cases);
                using var page = new TabPage { Header = header! };
                return page.Header == (header ?? string.Empty);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that whatever is added and removed, the page's children are the ones added and not yet removed, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddsAndRemoves_KeepTheChildrenInOrder() =>
        await Assert.That(PanelChildrenChecks.FollowAList(static () => new TabPage())).IsTrue();

    /// <summary>Verifies that input leaves the page's header and closable setting alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheHeaderAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new TabPage { Header = Settings, IsClosable = true },
            static page => page.Header == Settings && page.IsClosable)).IsTrue();
}
