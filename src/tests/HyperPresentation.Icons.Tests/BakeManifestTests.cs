// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the text the bake hands the generator its work in.</summary>
public sealed class BakeManifestTests
{
    /// <summary>The most entries a manifest has in a fuzzer.</summary>
    private const int MostEntries = 4;

    /// <summary>The most characters a name or a path has in a fuzzer.</summary>
    private const int MostText = 8;

    /// <summary>The most bytes a baked icon has in a fuzzer.</summary>
    private const int MostBytes = 16;

    /// <summary>The characters a fuzzer's text is made of: the ones that would break a line, a word or a string if they were not encoded.</summary>
    private const string Alphabet = "ab \n\ré中\"\\=";

    /// <summary>A layout path the tests use.</summary>
    private const string LayoutPath = "/project/Hub.ui.json";

    /// <summary>The text of a manifest of one baked icon.</summary>
    private const string BakedLine = "bWFyaw== bWFyay5zdmc= 0 AAECAw==";

    /// <summary>Gets entries of every status, with text that needs encoding.</summary>
    private static Gen<ManifestEntry> Entries { get; } = Gen.Select(Text, Text, Gen.Enum<BakeStatus>(), Gen.Byte.Array[0, MostBytes], Text, static (name, file, status, bytes, message) =>
        new ManifestEntry(name, file, status, status == BakeStatus.Baked ? Convert.ToBase64String(bytes) : message));

    /// <summary>Gets text made of the characters that need encoding.</summary>
    private static Gen<string> Text => Gen.String[Gen.Char[Alphabet], 0, MostText];

    /// <summary>Verifies that a manifest written and read again is the same manifest, and that its parts are what was written.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_ThenRead_GivesTheSameManifest()
    {
        var manifest = new BakeManifest(LayoutPath, "Linux", new([new("mark", "mark.svg", BakeStatus.Baked, "AAECAw=="), new("gone", "gone.svg", BakeStatus.Missing, "the file\ncannot be read")]));

        var read = BakeManifest.Read(manifest.Write());

        await Assert.That(read).IsEqualTo(manifest);
        await Assert.That(read!.Entries.Length).IsEqualTo(1 + 1);
        await Assert.That(BakeManifest.Extension).IsEqualTo(".hpicons");
    }

    /// <summary>Verifies that empty lines are passed over and the layout's and the end point's names are not read as entries.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_PassesOverEmptyLines()
    {
        var read = BakeManifest.Read($"hpicons 1\n{Convert.ToBase64String("l"u8)}\n{Convert.ToBase64String("Linux"u8)}\n\n{BakedLine}\n\n");

        await Assert.That(read).IsNotNull();
        await Assert.That(read!.Layout).IsEqualTo("l");
        await Assert.That(read.Entries.Length).IsEqualTo(1);
        await Assert.That(read.Entries[0].Text).IsEqualTo("AAECAw==");
    }

    /// <summary>Verifies that text that is not a manifest is not read as one.</summary>
    /// <param name="text">The text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments("hpicons 1")]
    [Arguments("hpicons 2\nbA==\nTGludXg=\n")]
    [Arguments("hpicons 1\n!\nTGludXg=\n")]
    [Arguments("hpicons 1\nbA==\n!\n")]
    [Arguments("hpicons 1\nbA==\nTGludXg=\nbWFyaw== bWFyay5zdmc=")]
    [Arguments("hpicons 1\nbA==\nTGludXg=\nbWFyaw== bWFyay5zdmc= x AAECAw==")]
    [Arguments("hpicons 1\nbA==\nTGludXg=\nbWFyaw== bWFyay5zdmc= 9 AAECAw==")]
    [Arguments("hpicons 1\nbA==\nTGludXg=\nbWFyaw== bWFyay5zdmc= -1 AAECAw==")]
    [Arguments("hpicons 1\nbA==\nTGludXg=\n! bWFyay5zdmc= 0 AAECAw==")]
    [Arguments("hpicons 1\nbA==\nTGludXg=\nbWFyaw== ! 0 AAECAw==")]
    [Arguments("hpicons 1\nbA==\nTGludXg=\nbWFyaw== bWFyay5zdmc= 1 !")]
    [Arguments("hpicons 1\n/w==\nTGludXg=\nbWFyaw== bWFyay5zdmc= 0 AAECAw==")]
    public async Task Read_TextThatIsNotAManifest_GivesNull(string text) => await Assert.That(BakeManifest.Read(text)).IsNull();

    /// <summary>Fuzzes the format: any entries, with any text, are read back as they were written.</summary>
    [Test]
    [Category("Fuzz")]
    public void Write_AnyManifest_IsReadBack() =>
        Gen.Select(Text, Text, Entries.Array[0, MostEntries]).Sample(
            static (layout, endPoint, entries) =>
            {
                var manifest = new BakeManifest(layout, endPoint, new(entries));
                if (BakeManifest.Read(manifest.Write()) != manifest)
                {
                    throw new InvalidOperationException("A manifest was not read back as written.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the reader: any text is read as a manifest or as nothing, and never throws.</summary>
    [Test]
    [Category("Fuzz")]
    public void Read_AnyText_NeverThrows() => Gen.String.Sample(static text => _ = BakeManifest.Read(text), iter: FuzzCounts.Iterations);
}
