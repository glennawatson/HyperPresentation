// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using CsCheck;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks that the analyzer's format tests accept exactly what the framework's attributes accept.</summary>
public sealed class TextFormatParityTests
{
    /// <summary>The longest text made.</summary>
    private const int Longest = 24;

    /// <summary>Gets pieces the formats are made of, so that near misses are common.</summary>
    private static string[] Pieces { get; } =
    [
        "a", "Z", "0", "1", "4", "9", " ", "\t", "\r", "\n", "@", ".", "-", "+", "(", ")", "=", "/", ":", "_", "#", "é",
        "http://", "HTTPS://", "ftp://", "ext.", "EXT", "x", "4111111111111111", "aGk=", ".png", ".Md", "==", "\0", "\\",
    ];

    /// <summary>Gets a text made of the pieces.</summary>
    private static Gen<string> Texts { get; } = Gen.Int[0, Pieces.Length - 1].Select(static index => Pieces[index]).Array[0, Longest / (1 + 1 + 1)].Select(string.Concat);

    /// <summary>Verifies each format agrees with the framework's attribute on any text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Formats_AgreeWithTheFramework()
    {
        var url = new UrlAttribute();
        var mail = new EmailAddressAttribute();
        var phone = new PhoneAttribute();
        var card = new CreditCardAttribute();
        var data = new Base64StringAttribute();
        var pictures = new FileExtensionsAttribute();
        var documents = new FileExtensionsAttribute { Extensions = "Txt, .md" };

        Texts.Sample(
            text =>
            {
                Agree(nameof(url), text, TextFormats.IsUrl(text), url.IsValid(text));
                Agree(nameof(mail), text, TextFormats.IsEmail(text), mail.IsValid(text));
                Agree(nameof(phone), text, TextFormats.IsPhone(text), phone.IsValid(text));
                Agree(nameof(card), text, TextFormats.IsCreditCard(text), card.IsValid(text));
                Agree(nameof(data), text, TextFormats.IsBase64(text), data.IsValid(text));
                Agree(nameof(pictures), text, TextFormats.HasExtension(text, TextFormats.Extensions(null)), pictures.IsValid(text));
                Agree(nameof(documents), text, TextFormats.HasExtension(text, TextFormats.Extensions(documents.Extensions)), documents.IsValid(text));
            },
            iter: FuzzCounts.Iterations * (Longest + Longest));

        await Assert.That(pictures.Extensions).IsNotEmpty();
    }

    /// <summary>Fails when the two answers differ.</summary>
    /// <param name="format">The format.</param>
    /// <param name="text">The text tested.</param>
    /// <param name="ours">The analyzer's answer.</param>
    /// <param name="theirs">The framework's answer.</param>
    /// <exception cref="InvalidOperationException">The answers differ.</exception>
    private static void Agree(string format, string text, bool ours, bool theirs)
    {
        if (ours != theirs)
        {
            throw new InvalidOperationException($"{format} '{text}': ours {ours}, the framework's {theirs}");
        }
    }
}
