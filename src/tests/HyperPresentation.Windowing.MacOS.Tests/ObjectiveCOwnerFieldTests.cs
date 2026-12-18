// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// How the pointer field of a class made at run time points an instance at its managed owner. The instances here are blocks of
/// native memory laid out as the runtime lays out an instance with the field, so the tests need no Mac.
/// </summary>
public sealed class ObjectiveCOwnerFieldTests
{
    /// <summary>The field's offset: after the instance's class pointer, as the runtime places the first added field.</summary>
    private const int FieldOffset = 8;

    /// <summary>The stand-in instances of a generated run.</summary>
    private const int Instances = 3;

    /// <summary>The most steps one generated run takes.</summary>
    private const int MostSteps = 24;

    /// <summary>Verifies that an attached owner is found, a second attach replaces it, and a detach leaves none, twice over.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AttachFindAndDetach()
    {
        using var memory = new NativeInstances(1);
        var field = new ObjectiveCOwnerField(FieldOffset);
        var instance = memory[0];
        object first = new();
        object second = new();

        var before = field.OwnerOf(instance);
        field.Attach(instance, first);
        var found = field.OwnerOf(instance);
        field.Attach(instance, second);
        var replaced = field.OwnerOf(instance);
        field.Detach(instance);
        field.Detach(instance);

        using (Assert.Multiple())
        {
            await Assert.That(before).IsNull();
            await Assert.That(found).IsSameReferenceAs(first);
            await Assert.That(replaced).IsSameReferenceAs(second);
            await Assert.That(field.OwnerOf(instance)).IsNull();
            await Assert.That(Marshal.ReadIntPtr(instance.ToPointer(), FieldOffset)).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that no object has no owner and detaching it does nothing, and that a missing field or owner is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoObjectAndMissingPartsAreHandled()
    {
        var field = new ObjectiveCOwnerField(FieldOffset);
        field.Detach(ObjectiveCObject.None);

        using (Assert.Multiple())
        {
            await Assert.That(field.OwnerOf(ObjectiveCObject.None)).IsNull();
            await Assert.That(static () => new ObjectiveCOwnerField(-1)).Throws<ArgumentOutOfRangeException>();
            await Assert.That(() => field.Attach(new(1), null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Verifies that for any run of attaches and detaches over a few instances, each instance's owner is the one last attached, as a dictionary model says.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_MatchADictionaryModel()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, Instances - 1], Gen.Bool, static (instance, attach) => new OwnerStep(instance, attach)).List[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var memory = new NativeInstances(Instances);
                var field = new ObjectiveCOwnerField(FieldOffset);
                Dictionary<int, object> model = [];
                foreach (var step in steps)
                {
                    if (step.Attach)
                    {
                        object owner = new();
                        field.Attach(memory[step.Instance], owner);
                        model[step.Instance] = owner;
                        continue;
                    }

                    field.Detach(memory[step.Instance]);
                    _ = model.Remove(step.Instance);
                }

                var agrees = true;
                for (var i = 0; i < Instances; i++)
                {
                    agrees &= ReferenceEquals(field.OwnerOf(memory[i]), model.GetValueOrDefault(i));
                    field.Detach(memory[i]);
                }

                return agrees;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Zeroed native blocks that stand in for instances, freed when disposed.</summary>
    private sealed unsafe class NativeInstances : IDisposable
    {
        /// <summary>The bytes of a stand-in instance: the class pointer and the field.</summary>
        private const int InstanceBytes = 16;

        /// <summary>The blocks.</summary>
        private readonly nint[] _blocks;

        /// <summary>Initializes a new instance of the <see cref="NativeInstances"/> class.</summary>
        /// <param name="count">The number of instances.</param>
        internal NativeInstances(int count)
        {
            _blocks = new nint[count];
            for (var i = 0; i < count; i++)
            {
                _blocks[i] = (nint)NativeMemory.AllocZeroed(InstanceBytes);
            }
        }

        /// <summary>Gets an instance.</summary>
        /// <param name="index">Its place.</param>
        /// <returns>The instance.</returns>
        internal ObjectiveCObject this[int index] => new(_blocks[index]);

        /// <inheritdoc/>
        public void Dispose()
        {
            foreach (var block in _blocks)
            {
                NativeMemory.Free((void*)block);
            }
        }
    }

    /// <summary>One step of a generated run.</summary>
    /// <param name="Instance">The instance it acts on.</param>
    /// <param name="Attach">Whether it attaches a new owner rather than detaching.</param>
    private sealed record OwnerStep(int Instance, bool Attach);
}
