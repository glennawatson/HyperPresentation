// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks an image view keeps the description it is given, and shows no picture until it is given one.</summary>
public sealed class ImageViewMemberTests
{
    /// <summary>The description in the example tests.</summary>
    private const string Logo = "Company logo";

    /// <summary>Verifies that a new view has no picture and no description.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoPictureAndNoDescription()
    {
        using var view = new ImageView();

        using (Assert.Multiple())
        {
            await Assert.That(view.Image).IsNull();
            await Assert.That(view.Frames).IsNull();
            await Assert.That(view.Description).IsEmpty();
        }
    }

    /// <summary>Verifies that the description reads back, and a missing one becomes empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Description_ReadsBack_AndNullBecomesEmpty()
    {
        using var view = new ImageView { Description = Logo };
        var description = view.Description;

        view.Description = null!;

        using (Assert.Multiple())
        {
            await Assert.That(description).IsEqualTo(Logo);
            await Assert.That(view.Description).IsEmpty();
        }
    }

    /// <summary>Verifies that releasing the video of a view that has none changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReleaseVideo_WithNoVideo_ChangesNothing()
    {
        using var view = new ImageView { Description = Logo };

        view.ReleaseVideo();

        using (Assert.Multiple())
        {
            await Assert.That(view.Video).IsNull();
            await Assert.That(view.Description).IsEqualTo(Logo);
        }
    }

    /// <summary>Verifies that any description is kept as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDescription_IsKeptAsGiven()
    {
        var cases = 0;
        FuzzInputs.Text.Sample(
            description =>
            {
                _ = Interlocked.Increment(ref cases);
                using var view = new ImageView { Description = description! };
                return view.Description == (description ?? string.Empty);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input leaves the description alone, and the view shows no picture.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheDescriptionAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new ImageView { Description = Logo },
            static view => view.Description == Logo && view.Image is null)).IsTrue();
}
