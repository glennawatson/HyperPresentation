// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Builds the library's plain values with generated fields and reads every field back.</summary>
public sealed class WindowingFieldFuzzTests
{
    /// <summary>Verifies that <see cref="MessageRequest"/> from Windowing reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindowingMessageRequest_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsMessageRequest(BuildMessageRequest(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="QuadBatch{TTile}"/> from Windowing reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindowingQuadBatch_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsQuadBatch(BuildQuadBatch(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="QuadVertex"/> from Windowing reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindowingQuadVertex_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsQuadVertex(BuildQuadVertex(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="ScreenPoint"/> from Windowing reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindowingScreenPoint_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsScreenPoint(BuildScreenPoint(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that <see cref="TextInputArea"/> from Windowing reads every field back as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindowingTextInputArea_ReadsItsFieldsBack()
    {
        var checkedCases = 0;
        Gen.ULong.Sample(
            seed =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ReadsTextInputArea(BuildTextInputArea(new(seed)), new(seed));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Builds a MessageRequest from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static MessageRequest BuildMessageRequest(FieldValues fields) => new(
        Title: fields.Text(),
        Message: fields.Text(),
        Kind: (MessageKind)fields.Int(),
        Buttons: (MessageButtons)fields.Int());

    /// <summary>Builds a QuadBatch from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static QuadBatch<string> BuildQuadBatch(FieldValues fields) => new(
        IsClear: fields.Bool(),
        Tile: fields.Text(),
        Smooth: fields.Bool(),
        First: fields.Int(),
        Count: fields.Int(),
        Color: fields.UInt());

    /// <summary>Builds a QuadVertex from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static QuadVertex BuildQuadVertex(FieldValues fields) => new(
        X: fields.Float(),
        Y: fields.Float(),
        U: fields.Float(),
        V: fields.Float(),
        Color: fields.UInt());

    /// <summary>Builds a ScreenPoint from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static ScreenPoint BuildScreenPoint(FieldValues fields) => new(
        X: fields.Int(),
        Y: fields.Int());

    /// <summary>Builds a TextInputArea from the next fields.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>The value.</returns>
    private static TextInputArea BuildTextInputArea(FieldValues fields) => new(
        X: fields.Int(),
        Y: fields.Int(),
        Width: fields.Int(),
        Height: fields.Int());

    /// <summary>Tells whether a MessageRequest holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsMessageRequest(MessageRequest value, FieldValues fields) => FieldValues.All(
        Equals(value.Title, fields.Text()),
        Equals(value.Message, fields.Text()),
        Equals(value.Kind, (MessageKind)fields.Int()),
        Equals(value.Buttons, (MessageButtons)fields.Int()));

    /// <summary>Tells whether a QuadBatch holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsQuadBatch(in QuadBatch<string> value, FieldValues fields) => FieldValues.All(
        Equals(value.IsClear, fields.Bool()),
        Equals(value.Tile, fields.Text()),
        Equals(value.Smooth, fields.Bool()),
        Equals(value.First, fields.Int()),
        Equals(value.Count, fields.Int()),
        Equals(value.Color, fields.UInt()));

    /// <summary>Tells whether a QuadVertex holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsQuadVertex(in QuadVertex value, FieldValues fields) => FieldValues.All(
        Equals(value.X, fields.Float()),
        Equals(value.Y, fields.Float()),
        Equals(value.U, fields.Float()),
        Equals(value.V, fields.Float()),
        Equals(value.Color, fields.UInt()));

    /// <summary>Tells whether a ScreenPoint holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsScreenPoint(in ScreenPoint value, FieldValues fields) => FieldValues.All(
        Equals(value.X, fields.Int()),
        Equals(value.Y, fields.Int()));

    /// <summary>Tells whether a TextInputArea holds the next fields.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether every field matches.</returns>
    private static bool ReadsTextInputArea(in TextInputArea value, FieldValues fields) => FieldValues.All(
        Equals(value.X, fields.Int()),
        Equals(value.Y, fields.Int()),
        Equals(value.Width, fields.Int()),
        Equals(value.Height, fields.Int()));
}
