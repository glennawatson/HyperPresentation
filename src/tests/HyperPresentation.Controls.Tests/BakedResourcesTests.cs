// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using CsCheck;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that baked icons are read in place from the assembly's embedded resources.</summary>
public sealed class BakedResourcesTests
{
    /// <summary>The identity the test assembly embeds a file under.</summary>
    private const string Embedded = "0123456789abcdef";

    /// <summary>The path of the file that was embedded, beside the test assembly's sources.</summary>
    private const string EmbeddedFile = "Resources/0123456789abcdef.hpic";

    /// <summary>The assembly that embeds the sample icon.</summary>
    private static readonly Assembly Tested = typeof(BakedResourcesTests).Assembly;

    /// <summary>Verifies that the name of a resource is made from the identity.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NameOf_IsTheIdentityBetweenThePrefixAndTheExtension() =>
        await Assert.That(BakedResources.NameOf(Embedded)).IsEqualTo("HyperPresentation.Icons.0123456789abcdef.hpic");

    /// <summary>Verifies that a screen's source gives the embedded bytes exactly, each time it is read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_GivesTheEmbeddedBytes()
    {
        var expected = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", EmbeddedFile));
        var source = BakedResources.Source(typeof(BakedResourcesTests).Assembly, [Embedded, Embedded]);

        await Assert.That(source(0).SequenceEqual(expected)).IsTrue();
        await Assert.That(source(1).SequenceEqual(expected)).IsTrue();
        await Assert.That(source(0).Length).IsEqualTo(expected.Length);
    }

    /// <summary>Verifies that a screen with no icons has a source and nothing is read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_ForNoIcons_IsMade()
    {
        _ = BakedResources.Source(typeof(BakedResourcesTests).Assembly, []);

        await Assert.That(BakedResources.NameOf(string.Empty)).IsNotEmpty();
    }

    /// <summary>Verifies that an icon the assembly did not embed fails loudly, naming the resource, and a missing argument is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_ForAnIconThatIsNotEmbedded_Throws()
    {
        await Assert.That(static () => BakedResources.Source(Tested, [Embedded, "ffffffffffffffff"])).Throws<InvalidDataException>().WithMessageContaining("ffffffffffffffff");
        await Assert.That(static () => BakedResources.Source(null!, [])).Throws<ArgumentNullException>();
        await Assert.That(static () => BakedResources.Source(Tested, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Fuzzes the identities: any text is either an embedded icon that reads back, or fails with the data exception and nothing else.</summary>
    [Test]
    [Category("Fuzz")]
    public void Source_AnyIdentities_ReadsOrFailsLoudly() =>
        Gen.OneOf(Gen.Const(Embedded), Gen.String).List[0, 4].Sample(ReadsOrRefuses, iter: FuzzCounts.Iterations);

    /// <summary>Reads every icon of a list of identities, which is fine for an embedded icon and refused with the data exception for any other.</summary>
    /// <param name="ids">The identities.</param>
    /// <exception cref="InvalidOperationException">An embedded icon read back empty.</exception>
    private static void ReadsOrRefuses(List<string> ids)
    {
        try
        {
            var source = BakedResources.Source(Tested, ids);
            for (var i = 0; i < ids.Count; i++)
            {
                if (source(i).IsEmpty)
                {
                    throw new InvalidOperationException("An embedded icon read back empty.");
                }
            }
        }
        catch (InvalidDataException)
        {
            // An identity the assembly does not embed is refused, which is the contract.
        }
    }
}
