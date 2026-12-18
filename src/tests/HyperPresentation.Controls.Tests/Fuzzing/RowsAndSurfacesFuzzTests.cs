// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes menu rows, list contents, labels, tabs, tags, avatars, skeletons, surfaces, the control look and the control sizes.</summary>
public sealed class RowsAndSurfacesFuzzTests
{
    /// <summary>The largest scale a display is drawn at.</summary>
    private const double LargestScale = 4;

    /// <summary>The most lines a skeleton draws.</summary>
    private const int MostLines = 8;

    /// <summary>The most entries in a list.</summary>
    private const int MostItems = 6;

    /// <summary>Verifies that a menu row and a list keep what they are given, that missing texts and lists read as empty, and that rows draw the same twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task MenuRowsAndLists_AnyParts_ReadBackAndDrawTheSame()
    {
        var checkedCases = 0;
        Gen.Select(PainterRuns.Boxes, PainterRuns.Words, PainterRuns.Words, Gen.Bool, Gen.Bool, PainterRuns.States).Sample(
            (bounds, text, shortcut, checkable, submenu, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var row = new MenuRow(text, shortcut, checkable, submenu) { IsRadio = submenu, IsHeading = checkable, IconName = text, AccessKeyAt = text.Length };
                var missing = new MenuRow(null!, null!, checkable, submenu) { IconName = null! };
                var list = new ListContent(null!, -1, -1, 0);
                var size = MenuPainter.MeasureRow(look, row);
                var title = new AccessText(text, 0, Key.A);
                return row.Text == text && row.Shortcut == shortcut && row.IsRadio == submenu && row.IsHeading == checkable && row.IconName == text && row.Icon is null
                    && row.AccessKeyAt == text.Length && missing.Text.Length == 0 && missing.Shortcut.Length == 0 && missing.IconName.Length == 0
                    && list.Items.Count == 0 && list.Checked is null && list.Bars == default
                    && size.Width >= 0 && MenuPainter.SeparatorHeight(look) > 0
                    && PainterRuns.Repeats((pass, shown) => MenuPainter.Popup(pass, shown, bounds))
                    && PainterRuns.Repeats((pass, shown) => MenuPainter.Row(pass, shown, bounds, row, state))
                    && PainterRuns.Repeats((pass, shown) => MenuPainter.Separator(pass, shown, bounds))
                    && PainterRuns.Repeats((pass, shown) => MenuPainter.Title(pass, shown, bounds, title, state));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that labels of every kind and tabs measure finitely, that a closable tab is no narrower, and that both draw the same twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task LabelsAndTabs_AnyTextAndKind_MeasureAndDrawTheSame()
    {
        var kinds = Enum.GetValues<LabelKind>();
        var checkedCases = 0;
        Gen.Select(PainterRuns.Boxes, PainterRuns.Words, PainterRuns.Words, Gen.Int[0, kinds.Length - 1], Gen.Bool, PainterRuns.States).Sample(
            (bounds, text, template, kindAt, closable, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var kind = kinds[kindAt];
                var label = LabelPainter.Measure(look, text, kind);
                var reserved = LabelPainter.Measure(look, text, kind, template);
                var tab = TabPainter.Measure(look, text);
                var wider = TabPainter.Measure(look, text, true);
                var close = TabPainter.CloseBounds(look, bounds);
                return label.Width >= 0 && double.IsFinite(label.Width) && reserved.Width >= label.Width && wider.Width >= tab.Width && PainterRuns.Same(close.Width, close.Height)
                    && PainterRuns.Repeats((pass, shown) => LabelPainter.Draw(pass, shown, bounds, text, kind, state))
                    && PainterRuns.Repeats((pass, shown) => TabPainter.Strip(pass, shown, bounds))
                    && PainterRuns.Repeats((pass, shown) => TabPainter.Draw(pass, shown, bounds, text, state))
                    && PainterRuns.Repeats((pass, shown) => TabPainter.Draw(pass, shown, bounds, text, closable, state));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that tags, avatars and skeletons measure finitely, that initials and avatar colours follow the name alone, and that each draws the same twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Tokens_AnyNameAndShape_FollowTheNameAndDrawTheSame()
    {
        var shapes = Enum.GetValues<SkeletonShape>();
        var checkedCases = 0;
        Gen.Select(PainterRuns.Boxes, Gen.String, Gen.Bool, Gen.Int[0, shapes.Length - 1], Gen.Int[-1, MostLines], PainterRuns.States).Sample(
            (bounds, name, removable, shapeAt, lines, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var shape = shapes[shapeAt];
                var initials = TokenPainter.Initials(name);
                var fill = TokenPainter.AvatarColor(look, name);
                var tag = TokenPainter.MeasureTag(look, name, removable);
                var cross = TokenPainter.RemoveBounds(look, bounds);
                return initials.Length <= 4 && initials == TokenPainter.Initials($"  {name}  ") && TokenPainter.Initials(null).Length == 0
                    && fill == TokenPainter.AvatarColor(look, name) && tag.Width >= 0 && PainterRuns.Same(cross.Width, cross.Height)
                    && TokenPainter.MeasureAvatar(look).Width > 0 && TokenPainter.MeasureSkeleton(look, shape, lines).Width >= 0
                    && PainterRuns.Repeats((pass, shown) => TokenPainter.Tag(pass, shown, bounds, name, removable, removable, state))
                    && PainterRuns.Repeats((pass, shown) => TokenPainter.Avatar(pass, shown, bounds, initials, fill, null, fill))
                    && PainterRuns.Repeats((pass, shown) => TokenPainter.Skeleton(pass, shown, bounds, shape, lines));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that every surface draws the same twice and a group's fill is stable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Surfaces_AnyBox_DrawTheSame()
    {
        var checkedCases = 0;
        PainterRuns.Boxes.Sample(
            bounds =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                return SurfacePainter.GroupFill(look) == SurfacePainter.GroupFill(look)
                    && PainterRuns.Repeats((pass, shown) => SurfacePainter.Window(pass, shown, bounds))
                    && PainterRuns.Repeats((pass, shown) => SurfacePainter.HeaderBar(pass, shown, bounds))
                    && PainterRuns.Repeats((pass, shown) => SurfacePainter.Group(pass, shown, bounds))
                    && PainterRuns.Repeats((pass, shown) => SurfacePainter.Card(pass, shown, bounds))
                    && PainterRuns.Repeats((pass, shown) => SurfacePainter.Separator(pass, shown, bounds));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that the sizes of any display scale are at least a pixel and grow with the scale, and that the look's text styles follow them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task MetricsAndLook_AnyScale_AreAtLeastAPixelAndGrow()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Double[0, LargestScale], Gen.Double[0, LargestScale], Gen.Bool).Sample(
            (first, second, still) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var small = ControlMetrics.For(Math.Min(first, second));
                var large = ControlMetrics.For(Math.Max(first, second));
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes) with { Metrics = large, ReduceMotion = still, ScrollBars = new(still, null, null) };
                return small.ControlHeight >= 1 && small.RowHeight >= 1 && large.ControlHeight >= small.ControlHeight && large.TextSize >= small.TextSize
                    && ControlMetrics.For(1) == ControlMetrics.Default && look.Body.Size == large.TextSize && look.Strong.Size == large.TextSize
                    && look.Body != look.Strong && look.ReduceMotion == still && look.ScrollBars.AlwaysShowTrack == still && look.Icons is null;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a list keeps any items, selection and checks it is given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ListContent_AnyParts_ReadBack()
    {
        var checkedCases = 0;
        Gen.Select(PainterRuns.Words.Array[0, MostItems], FuzzValues.Int, FuzzValues.Int, FuzzValues.Double).Sample(
            (items, selected, hovered, scroll) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var checks = new HashSet<int> { selected, hovered };
                var list = new ListContent(items, selected, hovered, scroll) { Checked = checks };
                return list.Items == items && list.Selected == selected && list.Hovered == hovered && PainterRuns.Same(list.Scroll, scroll) && list.Checked == checks;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
