// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that the colour a vector follows is found and made black for any document, and that nothing else about the document changes.</summary>
public sealed class SvgTextFuzzTests
{
    /// <summary>The most pieces a generated document is made of.</summary>
    private const int MostPieces = 8;

    /// <summary>Gets documents made of pieces of markup, with the colour a control gives written in several letter cases.</summary>
    private static Gen<string> Documents { get; } =
        Gen.OneOf("currentColor", "CURRENTCOLOR", "currentcolor", "cUrReNtCoLoR", "fill=\"", "\"", "#fff", "<svg>", "</svg>", " ", "current", "Color")
            .Array[0, MostPieces].Select(string.Concat);

    /// <summary>Fuzzes the search: a document uses the colour exactly when it has the word in any letter case.</summary>
    [Test]
    [Category("Fuzz")]
    public void UsesCurrentColor_AnyDocument_IsTrueExactlyWhenItHasTheWord() =>
        Documents.Sample(
            static text =>
            {
                var expected = text.Contains("currentcolor", StringComparison.OrdinalIgnoreCase);
                if (SvgText.UsesCurrentColor(Encoding.UTF8.GetBytes(text)) != expected)
                {
                    throw new InvalidOperationException($"\"{text}\" was not searched for the colour right.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes making the colour black: the result has no colour word left, is black where it was, is the same again, and is the document when it had none.</summary>
    [Test]
    [Category("Fuzz")]
    public void BlackenCurrentColor_AnyDocument_ReplacesEveryWordAndChangesNothingElse() =>
        Documents.Sample(
            static text =>
            {
                var bytes = Encoding.UTF8.GetBytes(text);
                var blackened = SvgText.BlackenCurrentColor(bytes);
                var expected = Replace(text);
                if (Encoding.UTF8.GetString(blackened) != expected || SvgText.UsesCurrentColor(blackened) || !SvgText.BlackenCurrentColor(blackened).SequenceEqual(blackened)
                    || (!SvgText.UsesCurrentColor(bytes) && !blackened.SequenceEqual(bytes)))
                {
                    throw new InvalidOperationException($"\"{text}\" was not made black right.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Makes a document black the plain way: scans for the word at each place without looking at letter case.</summary>
    /// <param name="text">The document.</param>
    /// <returns>The document with each colour word black.</returns>
    private static string Replace(string text)
    {
        const string Word = "currentColor";
        var result = new StringBuilder();
        var at = 0;
        while (at < text.Length)
        {
            if (string.Compare(text, at, Word, 0, Word.Length, StringComparison.OrdinalIgnoreCase) == 0)
            {
                _ = result.Append("#000000");
                at += Word.Length;
            }
            else
            {
                _ = result.Append(text[at]);
                at++;
            }
        }

        return result.ToString();
    }
}
