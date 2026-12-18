// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a dialog that is not shown ignores closing and accepting, and keeps the title it is given.</summary>
public sealed class DialogMemberTests
{
    /// <summary>The title in the example tests.</summary>
    private const string Heading = "Save changes?";

    /// <summary>Verifies that a new dialog has no title and has not been accepted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoTitleAndIsNotAccepted()
    {
        using var dialog = new Dialog();

        using (Assert.Multiple())
        {
            await Assert.That(dialog.Title).IsEmpty();
            await Assert.That(dialog.IsAccepted).IsFalse();
            await Assert.That(dialog.DialogResult).IsNull();
        }
    }

    /// <summary>Verifies that the title reads back and a missing title becomes empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Title_ReadsBack_AndNullBecomesEmpty()
    {
        using var dialog = new Dialog { Title = Heading };
        var title = dialog.Title;

        dialog.Title = null!;

        using (Assert.Multiple())
        {
            await Assert.That(title).IsEqualTo(Heading);
            await Assert.That(dialog.Title).IsEmpty();
        }
    }

    /// <summary>Verifies that accepting, closing and setting a result on a dialog that is not shown signal nothing and accept nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AcceptAndClose_WhenNotShown_DoNothing()
    {
        using var dialog = new Dialog();
        var closes = 0;
        using var watch = dialog.Closed.SubscribeSafe(_ => closes++);

        dialog.Accept();
        dialog.Close();
        dialog.DialogResult = true;

        using (Assert.Multiple())
        {
            await Assert.That(closes).IsEqualTo(0);
            await Assert.That(dialog.IsAccepted).IsFalse();
        }
    }

    /// <summary>Verifies that any title is kept as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTitle_IsKeptAsGiven()
    {
        var cases = 0;
        FuzzInputs.Text.Sample(
            title =>
            {
                _ = Interlocked.Increment(ref cases);
                using var dialog = new Dialog { Title = title! };
                return dialog.Title == (title ?? string.Empty);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that whatever is added and removed, the dialog's children are the ones added and not yet removed, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddsAndRemoves_KeepTheChildrenInOrder() =>
        await Assert.That(PanelChildrenChecks.FollowAList(static () => new Dialog())).IsTrue();
}
