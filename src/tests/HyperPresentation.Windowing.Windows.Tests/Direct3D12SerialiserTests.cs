// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using System.Text;
using CsCheck;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Rendering.Direct3D12.Interop;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks how the Direct3D 12 back end serialises a root signature, reads the text of a Direct3D blob, and maps an upload buffer for
/// writing. The blob reading touches no GPU and runs on every operating system; the rest runs only on Windows.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3D12SerialiserTests
{
    /// <summary>The first root signature version (D3D_ROOT_SIGNATURE_VERSION_1).</summary>
    private const uint FirstVersion = 1;

    /// <summary>A root signature version Direct3D 12 does not have.</summary>
    private const uint UnknownVersion = 99;

    /// <summary>The bytes an upload buffer is asked to hold.</summary>
    private const int UploadBytes = 4_096;

    /// <summary>The longest text the fuzz test gives a blob.</summary>
    private const int LongestText = 40;

    /// <summary>The most terminators the fuzz test puts after the text.</summary>
    private const int MostTerminators = 6;

    /// <summary>The characters a serialiser or compiler ends a message with.</summary>
    private const string Terminators = "\0\r\n ";

    /// <summary>Verifies that no blob reads as no text, and that a message with the terminators a compiler adds reads without them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BlobText_NoBlobOrTerminatedText_ReadsTheMessage()
    {
        var none = NoBlobText();
        var terminated = TextOf("The root signature is wrong.\r\n\0");
        var empty = TextOf(string.Empty);
        var onlyTerminators = TextOf(Terminators);

        using (Assert.Multiple())
        {
            await Assert.That(none).IsEqualTo(string.Empty);
            await Assert.That(terminated).IsEqualTo("The root signature is wrong.");
            await Assert.That(empty).IsEqualTo(string.Empty);
            await Assert.That(onlyTerminators).IsEqualTo(string.Empty);
        }
    }

    /// <summary>Verifies that for any text followed by any run of terminators, the blob reads as the text alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task BlobText_AnyTextAndTerminators_ReadsTheTextAlone()
    {
        var checkedCases = 0;
        Gen.Select(Gen.String[Gen.Char.AlphaNumeric, 0, LongestText], Gen.String[Gen.Char[Terminators], 0, MostTerminators]).Sample(
            (text, ending) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return TextOf(text + ending) == text;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a description Direct3D 12 accepts serialises to a blob.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Serialise_EmptyDescription_GivesABlob() =>
        await Assert.That(SerialisedSize()).IsGreaterThan(0);

    /// <summary>Verifies that a description the serialiser rejects is an exception that says what was being done.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Serialise_UnknownVersion_IsAnExceptionThatNamesTheAction() =>
        await Assert.That(SerialiseUnknownVersion()).Contains("serialise the root signature");

    /// <summary>Verifies that an upload buffer maps for writing, grows when asked for more, and is mapped again after it grew.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UploadBuffer_Ensure_MapsForWritingAndGrows()
    {
        var growth = GrowUploadBuffer();

        using (Assert.Multiple())
        {
            await Assert.That(growth.FirstMapped).IsTrue();
            await Assert.That(growth.FirstCapacity).IsGreaterThanOrEqualTo(UploadBytes);
            await Assert.That(growth.SecondCapacity).IsGreaterThanOrEqualTo(UploadBytes + UploadBytes);
            await Assert.That(growth.SecondMapped).IsTrue();
        }
    }

    /// <summary>Reads the text of no blob.</summary>
    /// <returns>What <see cref="BlobText.Read"/> read.</returns>
    private static string NoBlobText() => BlobText.Read(null);

    /// <summary>Serialises an empty root signature and gives the size of the blob.</summary>
    /// <returns>The size in bytes.</returns>
    private static int SerialisedSize()
    {
        using var blob = Direct3D12PipelineParts.Serialise(default(RootSignatureDescription), FirstVersion);
        return (int)blob.Value.BufferSize();
    }

    /// <summary>Calls the serialiser with a version it does not know and gives the message of the exception.</summary>
    /// <returns>The message, or an empty string when nothing was thrown.</returns>
    private static string SerialiseUnknownVersion()
    {
        try
        {
            Direct3D12PipelineParts.Serialise(default(RootSignatureDescription), UnknownVersion).Dispose();
            return string.Empty;
        }
        catch (InvalidOperationException ex)
        {
            return ex.Message;
        }
    }

    /// <summary>Asks an upload buffer for some bytes, then for more, and notes how it stood after each.</summary>
    /// <returns>The state after each request.</returns>
    private static UploadGrowth GrowUploadBuffer()
    {
        using var device = new Direct3D12Device(0);
        using var buffer = new Direct3D12UploadBuffer(device);

        buffer.Ensure(UploadBytes);
        var first = buffer.Mapped[..UploadBytes];
        first.Fill(byte.MaxValue);
        var firstCapacity = buffer.Capacity;
        buffer.Ensure(UploadBytes + UploadBytes);
        var second = buffer.Mapped[..(UploadBytes + UploadBytes)];
        second.Fill(byte.MaxValue);

        return new(first.Length == UploadBytes, firstCapacity, buffer.Capacity, second.Length == UploadBytes + UploadBytes);
    }

    /// <summary>Reads the text of a stand-in blob that holds a message.</summary>
    /// <param name="message">The message, which is stored as UTF-8 bytes.</param>
    /// <returns>What <see cref="BlobText.Of"/> read.</returns>
    private static string TextOf(string message) => BlobText.Of(Encoding.UTF8.GetBytes(message));

    /// <summary>How an upload buffer stood after it was asked for some bytes and then for more.</summary>
    /// <param name="FirstMapped">Whether it was mapped after the first request.</param>
    /// <param name="FirstCapacity">Its capacity after the first request.</param>
    /// <param name="SecondCapacity">Its capacity after the second request.</param>
    /// <param name="SecondMapped">Whether it was mapped after the second request.</param>
    private sealed record UploadGrowth(bool FirstMapped, int FirstCapacity, int SecondCapacity, bool SecondMapped);
}
