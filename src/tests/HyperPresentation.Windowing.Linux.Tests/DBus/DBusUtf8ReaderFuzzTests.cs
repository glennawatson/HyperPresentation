// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests.DBus;

/// <summary>Fuzzes reading D-Bus text as the bytes the message holds, which makes no strings.</summary>
public sealed class DBusUtf8ReaderFuzzTests
{
    /// <summary>The longest signature the specification allows.</summary>
    private const int LongestSignature = 255;

    /// <summary>The most bytes of a body made up of anything.</summary>
    private const int MostBytes = 64;

    /// <summary>The codes signatures are made from, with one that names no type.</summary>
    private const string Codes = "ybnqiuxtdsogvh(){}az";

    /// <summary>Fuzzes strings and signatures: the bytes read are those the string forms decode.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyText_ReadsAsTheBytesWritten() =>
        Gen.Select(Gen.String[Gen.Char['a', 'z'], 0, MostBytes], Gen.Bool).Sample(
            static (text, bigEndian) =>
            {
                var builder = new WireBuilder(bigEndian);
                builder.String(text);
                builder.Signature(text);
                var bytes = builder.ToBytes();
                var reader = new DBusMessageReader(bytes, 0, bigEndian);
                var expected = Encoding.UTF8.GetBytes(text);
                var first = reader.ReadStringUtf8();
                var second = reader.ReadSignatureUtf8();
                return first.SequenceEqual(expected) && second.SequenceEqual(expected) && reader.Position == bytes.Length;
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes passing over values: a signature does the same as text and as bytes.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnySignature_SkipsAlikeAsTextAndAsBytes() =>
        Gen.Select(Gen.String[Gen.Char[Codes], 0, Codes.Length], Gen.Byte.Array[0, MostBytes], Gen.Bool).Sample(
            static (signature, body, bigEndian) =>
                Skip(body, bigEndian, signature) == SkipUtf8(body, bigEndian, Encoding.ASCII.GetBytes(signature)),
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies a signature longer than any, or one that is not ASCII, is refused.</summary>
    /// <param name="character">What the signature is made of.</param>
    /// <param name="length">How long it is.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments('y', LongestSignature + 1)]
    [Arguments('\u00e9', 1)]
    public async Task SkipValue_RefusesWhatIsNoSignature(char character, int length) =>
        await Assert.That(Skip(new byte[MostBytes], false, new(character, length))).IsEqualTo(-1);

    /// <summary>Fuzzes a setting sent twice: the second time gives the same instance back.</summary>
    [Test]
    [Category("Fuzz")]
    public void ASettingSentAgain_ChangesNothing() =>
        Gen.Select(
            Gen.OneOf(Gen.Const("color-scheme"), Gen.Const("contrast"), Gen.Const("reduced-motion"), Gen.Const("accent-color")),
            Gen.UInt[0, 1 + 1],
            Gen.Bool).Sample(
            static (key, value, bigEndian) =>
            {
                var builder = new WireBuilder(bigEndian);
                builder.String(LinuxSettingsReader.Appearance);
                builder.String(key);
                builder.Signature("u");
                builder.UInt32(value);
                var bytes = builder.ToBytes();
                var first = new DBusMessageReader(bytes, 0, bigEndian);
                var once = LinuxSettingsReader.ReadChanged(LinuxSettings.Unknown, ref first);
                var second = new DBusMessageReader(bytes, 0, bigEndian);
                return ReferenceEquals(LinuxSettingsReader.ReadChanged(once, ref second), once);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Passes over a value named by text.</summary>
    /// <param name="body">The bytes.</param>
    /// <param name="bigEndian">The order of their numbers.</param>
    /// <param name="signature">The signature.</param>
    /// <returns>Where reading ended, or -1 when the value was refused.</returns>
    private static int Skip(byte[] body, bool bigEndian, string signature)
    {
        try
        {
            var reader = new DBusMessageReader(body, 0, bigEndian);
            reader.SkipValue(signature);
            return reader.Position;
        }
        catch (InvalidDataException)
        {
            return -1;
        }
    }

    /// <summary>Passes over a value named by bytes.</summary>
    /// <param name="body">The bytes.</param>
    /// <param name="bigEndian">The order of their numbers.</param>
    /// <param name="signature">The signature.</param>
    /// <returns>Where reading ended, or -1 when the value was refused.</returns>
    private static int SkipUtf8(byte[] body, bool bigEndian, byte[] signature)
    {
        try
        {
            var reader = new DBusMessageReader(body, 0, bigEndian);
            reader.SkipValue(signature.AsSpan());
            return reader.Position;
        }
        catch (InvalidDataException)
        {
            return -1;
        }
    }
}
