// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the shaping options any writing mode, language, script, direction and features.</summary>
public sealed class ShapingOptionsFuzzTests
{
    /// <summary>Verifies the options keep every part they are given, the default has none, and copies are equal exactly when every part is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyParts_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        var features = Gen.Select(FuzzNumbers.Word, Gen.Int[0, 1], static (tag, value) => new FontFeature(tag, value)).Array[0, FuzzValues.ListLength].Null();
        Gen.Select(Gen.Enum<WritingMode>(), FuzzNumbers.Word.Null(), FuzzNumbers.Word.Null(), Gen.Enum<TextDirection>(), features).Sample(
            (mode, language, script, direction, list) =>
            {
                _ = cases.Add();
                var options = new ShapingOptions(mode) { Language = language, Script = script, Direction = direction, Features = list };
                var copy = options with { };
                options.Deconstruct(out var deconstructedMode);
                return options.WritingMode == mode && options.Language == language && options.Script == script && options.Direction == direction
                    && ReferenceEquals(options.Features, list) && deconstructedMode == mode && options == copy && options.GetHashCode() == copy.GetHashCode()
                    && options != options with { Direction = direction == TextDirection.Auto ? TextDirection.RightToLeft : TextDirection.Auto };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the default options are horizontal with automatic direction and no language, script or features, and are always the same object.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Default_IsHorizontalWithNothingSet()
    {
        using (Assert.Multiple())
        {
            await Assert.That(ShapingOptions.Default.WritingMode).IsEqualTo(WritingMode.Horizontal);
            await Assert.That(ShapingOptions.Default.Direction).IsEqualTo(TextDirection.Auto);
            await Assert.That(ShapingOptions.Default.Language).IsNull();
            await Assert.That(ShapingOptions.Default.Script).IsNull();
            await Assert.That(ShapingOptions.Default.Features).IsNull();
            await Assert.That(ShapingOptions.Default).IsSameReferenceAs(ShapingOptions.Default);
        }
    }
}
