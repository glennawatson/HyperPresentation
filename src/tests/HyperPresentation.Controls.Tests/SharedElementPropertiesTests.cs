// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the properties every element has, and the observable of each, on elements the build writes and on one written by hand.</summary>
public sealed class SharedElementPropertiesTests
{
    /// <summary>A size or distance.</summary>
    private const double Size = 40;

    /// <summary>A share between none and all.</summary>
    private const double Share = 0.5;

    /// <summary>A text.</summary>
    private const string Words = "Page list";

    /// <summary>Verifies the observable of each setting every element has gives the value it has now, then the new one.</summary>
    /// <param name="isPlain">Whether the element is written by hand, rather than by the build.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EverySetting_IsFollowed(bool isPlain)
    {
        using var element = Make(isPlain);
        using var menu = new Menu();

        using (Assert.Multiple())
        {
            await Follows(element.WhenIsEnabledChanged, value => element.IsEnabled = value, false);
            await Follows(element.WhenIsVisibleChanged, value => element.IsVisible = value, false);
            await Follows(element.WhenWidthChanged, value => element.Width = value, Size);
            await Follows(element.WhenHeightChanged, value => element.Height = value, Size);
            await Follows(element.WhenGrowChanged, value => element.Grow = value, 1D);
            await Follows(element.WhenDockChanged, value => element.Dock = value, DockSide.Left);
            await Follows(element.WhenOpacityChanged, value => element.Opacity = value, Share);
            await Follows(element.WhenOffsetXChanged, value => element.OffsetX = value, Size);
            await Follows(element.WhenOffsetYChanged, value => element.OffsetY = value, Size);
            await Follows(element.WhenToolTipChanged, value => element.ToolTip = value, Words);
            await Follows(element.WhenStyleChanged, value => element.Style = value, Words);
            await Follows(element.WhenContextMenuChanged, value => element.ContextMenu = value, menu);
        }
    }

    /// <summary>Verifies the observable of each thing said to a screen reader gives the value it has now, then the new one.</summary>
    /// <param name="isPlain">Whether the element is written by hand, rather than by the build.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EveryAccessibleSetting_IsFollowed(bool isPlain)
    {
        using var element = Make(isPlain);

        using (Assert.Multiple())
        {
            await Follows(element.WhenAccessibleNameChanged, value => element.AccessibleName = value, Words);
            await Follows(element.WhenAccessibleDescriptionChanged, value => element.AccessibleDescription = value, Words);
            await Follows(element.WhenAccessibleHintChanged, value => element.AccessibleHint = value, Words);
            await Follows(element.WhenAccessibleHeadingLevelChanged, value => element.AccessibleHeadingLevel = value, 1);
            await Follows(element.WhenAccessibleLandmarkChanged, value => element.AccessibleLandmark = value, AccessibleLandmark.Main);
            await Follows(element.WhenIsDecorativeChanged, value => element.IsDecorative = value, true);
            await Follows(element.WhenAnnouncesChangesChanged, value => element.AnnouncesChanges = value, true);
        }
    }

    /// <summary>Verifies the observable of each setting of a view of rows gives the value it has now, then the new one.</summary>
    /// <param name="isPlain">Whether the element is written by hand, rather than by the build.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EveryRowSetting_IsFollowed(bool isPlain)
    {
        using var element = Make(isPlain);

        using (Assert.Multiple())
        {
            await Follows(element.WhenVisibleRowsChanged, value => element.VisibleRows = value, 1);
            await Follows(element.WhenBarVisibilityChanged, value => element.BarVisibility = value, ScrollBarVisibility.Always);
            await Follows(element.WhenScrollStepChanged, value => element.ScrollStep = value, Size);
            await Follows(element.WhenThumbSizeChanged, value => element.ThumbSize = value, Size);
            await Follows(element.WhenFollowsSelectionChanged, value => element.FollowsSelection = value, false);
        }
    }

    /// <summary>Verifies the observable of each setting of a panel gives the value it has now, then the new one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryPanelSetting_IsFollowed()
    {
        using var panel = new Row();

        await Follows(panel.WhenSpacingChanged, value => panel.Spacing = value, Size);
        await Follows(panel.WhenPaddingChanged, value => panel.Padding = value, Size);
    }

    /// <summary>Verifies a share and a level out of range are brought into it.</summary>
    /// <param name="given">The value given.</param>
    /// <param name="share">The share kept.</param>
    /// <param name="level">The heading level kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1, 0, 0)]
    [Arguments(9, 1, 6)]
    public async Task SettingOutOfRange_IsBroughtIntoIt(int given, int share, int level)
    {
        foreach (var isPlain in new[] { false, true })
        {
            using var element = Make(isPlain);

            element.Opacity = given;
            element.AccessibleHeadingLevel = given;

            await Assert.That(element.Opacity).IsEqualTo(share);
            await Assert.That(element.AccessibleHeadingLevel).IsEqualTo(level);
        }
    }

    /// <summary>Verifies an offset that is no distance is none, and a missing text is empty.</summary>
    /// <param name="isPlain">Whether the element is written by hand, rather than by the build.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SettingThatIsNoValue_IsNone(bool isPlain)
    {
        using var element = Make(isPlain);

        element.OffsetX = double.NaN;
        element.OffsetY = double.PositiveInfinity;
        element.AccessibleName = null!;

        await Assert.That(element.OffsetX).IsEqualTo(0);
        await Assert.That(element.OffsetY).IsEqualTo(0);
        await Assert.That(element.AccessibleName).IsEmpty();
    }

    /// <summary>Makes a view of rows.</summary>
    /// <param name="isPlain">Whether it is written by hand, rather than by the build.</param>
    /// <returns>The view.</returns>
    private static IRowView Make(bool isPlain) => isPlain ? new PlainElement() : new TreeView();

    /// <summary>Checks an observable gives the value its property has, then the one it is set to, and no more once it is let go.</summary>
    /// <typeparam name="T">The property's type.</typeparam>
    /// <param name="values">The observable.</param>
    /// <param name="set">Sets the property.</param>
    /// <param name="changed">A value the property does not have yet.</param>
    /// <returns>A task representing the check.</returns>
    private static async Task Follows<T>(IObservable<T> values, Action<T> set, T changed)
    {
        var seen = new List<T>();
        using (values.SubscribeSafe(seen.Add))
        {
            set(changed);
            set(changed);
        }

        set(seen[0]);

        await Assert.That(seen.Count).IsEqualTo(1 + 1);
        await Assert.That(seen[0]).IsNotEqualTo(changed);
        await Assert.That(seen[1]).IsEqualTo(changed);
    }
}
