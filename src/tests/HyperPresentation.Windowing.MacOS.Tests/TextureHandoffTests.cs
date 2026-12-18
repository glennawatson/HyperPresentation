// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal;

namespace HyperPresentation.Windowing.Tests;

/// <summary>How a Metal tile and the render thread pass a texture so that exactly one of them retires it. It needs no Mac, so it runs everywhere.</summary>
public sealed class TextureHandoffTests
{
    /// <summary>The number of times the threads are raced against each other.</summary>
    private const int Races = 3_000;

    /// <summary>The id of the first texture a test makes.</summary>
    private const int FirstId = 1;

    /// <summary>The id of a second, different texture.</summary>
    private const int SecondId = 7;

    /// <summary>Verifies that a live tile keeps the texture it is given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAttach_LiveOwner_KeepsTheTexture()
    {
        var owner = new FakeTextureOwner();
        var texture = new FakeTexture(FirstId);
        FakeTexture? slot = null;

        var kept = TextureHandoff.TryAttach(ref slot, texture, owner);

        using (Assert.Multiple())
        {
            await Assert.That(kept).IsTrue();
            await Assert.That(slot).IsSameReferenceAs(texture);
            await Assert.That(owner.RetiredCount).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that a tile disposed before the texture arrived retires it and keeps nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAttach_DisposedOwner_RetiresTheTexture()
    {
        var owner = new FakeTextureOwner();
        owner.MarkDisposed();
        var texture = new FakeTexture(FirstId);
        FakeTexture? slot = null;

        var kept = TextureHandoff.TryAttach(ref slot, texture, owner);

        using (Assert.Multiple())
        {
            await Assert.That(kept).IsFalse();
            await Assert.That(slot).IsNull();
            await Assert.That(owner.WasRetired(texture)).IsTrue();
            await Assert.That(owner.RetiredCount).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that a different texture replaces the one held, which is retired rather than leaked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAttach_ReplacingATexture_RetiresThePrevious()
    {
        var owner = new FakeTextureOwner();
        var first = new FakeTexture(FirstId);
        var second = new FakeTexture(SecondId);
        var slot = (FakeTexture?)first;

        _ = TextureHandoff.TryAttach(ref slot, second, owner);

        using (Assert.Multiple())
        {
            await Assert.That(slot).IsSameReferenceAs(second);
            await Assert.That(owner.WasRetired(first)).IsTrue();
            await Assert.That(owner.RetiredCount).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that attaching the texture already held retires nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAttach_SameTexture_RetiresNothing()
    {
        var owner = new FakeTextureOwner();
        var texture = new FakeTexture(FirstId);
        var slot = (FakeTexture?)texture;

        _ = TextureHandoff.TryAttach(ref slot, texture, owner);

        await Assert.That(owner.RetiredCount).IsEqualTo(0);
    }

    /// <summary>Verifies that retiring empties the slot and hands the texture over once, however often it is asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Retire_CalledTwice_HandsTheTextureOverOnce()
    {
        var owner = new FakeTextureOwner();
        var texture = new FakeTexture(FirstId);
        var slot = (FakeTexture?)texture;

        TextureHandoff.Retire(ref slot, owner);
        TextureHandoff.Retire(ref slot, owner);

        using (Assert.Multiple())
        {
            await Assert.That(slot).IsNull();
            await Assert.That(owner.RetiredCount).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that retiring an empty slot hands nothing over.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Retire_EmptySlot_HandsNothingOver()
    {
        var owner = new FakeTextureOwner();
        FakeTexture? slot = null;

        TextureHandoff.Retire(ref slot, owner);

        await Assert.That(owner.RetiredCount).IsEqualTo(0);
    }

    /// <summary>
    /// Verifies that when the render thread attaches a texture while another thread disposes the tile, the texture is retired exactly
    /// once: no leak when the dispose comes first, and no double release when they overlap.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AttachRacingDispose_RetiresTheTextureExactlyOnce()
    {
        var wrong = 0;
        for (var race = 0; race < Races; race++)
        {
            var owner = new FakeTextureOwner();
            var texture = new FakeTexture(FirstId);
            FakeTexture? slot = null;
            var attach = Task.Run(() => TextureHandoff.TryAttach(ref slot, texture, owner));
            var dispose = Task.Run(() =>
            {
                owner.MarkDisposed();
                TextureHandoff.Retire(ref slot, owner);
            });
            await Task.WhenAll(attach, dispose);

            if (owner.RetiredCount != 1 || Volatile.Read(ref slot) is not null)
            {
                wrong++;
            }
        }

        await Assert.That(wrong).IsEqualTo(0);
    }
}
