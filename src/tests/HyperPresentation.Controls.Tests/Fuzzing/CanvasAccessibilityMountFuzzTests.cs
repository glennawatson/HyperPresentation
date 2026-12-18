// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks a mount of a canvas's accessible tree keeps what it was made for, takes any viewport and any run of starts and stops, and that ids of mounts compare by both parts.</summary>
public sealed class CanvasAccessibilityMountFuzzTests
{
    /// <summary>The most starts and stops in a run.</summary>
    private const int MostSteps = 10;

    /// <summary>Gets a box of any numbers.</summary>
    private static Gen<LayoutRect> Boxes { get; } = Gen.Select(
        FuzzValues.Double,
        FuzzValues.Double,
        FuzzValues.Double,
        FuzzValues.Double,
        static (x, y, width, height) => new LayoutRect(x, y, width, height));

    /// <summary>Verifies a mount holds its parts, keeps any viewport and any ids given to it, and survives any run of starts and stops.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Mount_AnyViewportAndRun_HoldsItsPartsAndSurvives()
    {
        var checkedCases = 0;
        Gen.Select(Boxes, Gen.Bool.Array[0, MostSteps], Gen.Int, Gen.Int).Sample(
            (viewport, starts, key, value) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var tree = new RecordingAccessibleCanvas();
                using var canvas = new Canvas { AccessibleContent = tree };
                using var column = new Column();
                column.Add(canvas);
                using var driver = new ElementDriver(column);
                using var reader = ElementAccessibility.Attach(driver.Host);
                using var registry = new CanvasAccessibility();
                var mount = new CanvasAccessibilityMount(registry, reader, canvas, tree);
                mount.Viewport = viewport;
                mount.Ids[key] = value;
                foreach (var start in starts)
                {
                    if (start)
                    {
                        mount.Start();
                    }
                    else
                    {
                        mount.Stop();
                    }
                }

                mount.Stop();
                var id = new CanvasAccessibleId(mount, key);
                return ReferenceEquals(mount.Canvas, canvas) && ReferenceEquals(mount.Owner, reader) && ReferenceEquals(mount.Tree, tree) && mount.Root == tree.RootId
                    && mount.Viewport == viewport && mount.Ids[key] == value && id.Mount == mount && id.Id == key && id != id with { Id = key == int.MaxValue ? key - 1 : key + 1 };
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }
}
