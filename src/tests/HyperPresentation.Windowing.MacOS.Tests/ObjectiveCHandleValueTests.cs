// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// The typed addresses of objects, classes, selectors and methods: each keeps exactly the address it was given and tells no object
/// apart, so a message never mixes them up. These make no native call, so they run without a Mac.
/// </summary>
public sealed class ObjectiveCHandleValueTests
{
    /// <summary>An address that stands for a function.</summary>
    private const nint Implementation = 0x2000;

    /// <summary>Verifies that no object, no class and the default selector are all the zero address.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Defaults_AreTheZeroAddress()
    {
        using (Assert.Multiple())
        {
            await Assert.That(ObjectiveCObject.None.IsNone).IsTrue();
            await Assert.That(ObjectiveCObject.None.ToPointer()).IsEqualTo(0);
            await Assert.That(default(ObjectiveCClass).IsNone).IsTrue();
            await Assert.That(default(ObjectiveCClass).AsObject).IsEqualTo(ObjectiveCObject.None);
            await Assert.That(default(ObjectiveCSelector).ToPointer()).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that for any address, each typed handle gives it back unchanged, and a class is the object of the same address.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddress_IsKeptUnchanged()
    {
        var checkedCases = 0;
        Gen.Long.Sample(
            value =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var address = (nint)value;
                var type = new ObjectiveCClass(address);
                return new ObjectiveCObject(address).ToPointer() == address
                    && new ObjectiveCObject(address).IsNone == (address == 0)
                    && new ObjectiveCSelector(address).ToPointer() == address
                    && type.ToPointer() == address
                    && type.IsNone == (address == 0)
                    && type.AsObject == new ObjectiveCObject(address);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a method keeps its selector, function and type encoding, and refuses an empty encoding.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Method_KeepsItsParts()
    {
        var selector = new ObjectiveCSelector(1);
        var method = new ObjectiveCMethod(selector, Implementation, "v@:@");

        using (Assert.Multiple())
        {
            await Assert.That(method.Selector).IsEqualTo(selector);
            await Assert.That(method.ToImplementationPointer()).IsEqualTo(Implementation);
            await Assert.That(method.Types).IsEqualTo("v@:@");
            await Assert.That(static () => new ObjectiveCMethod(default, Implementation, string.Empty)).Throws<ArgumentException>();
            await Assert.That(static () => new ObjectiveCMethod(default, Implementation, null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Verifies that no object has no owner and is never asked for its class, so a stray callback needs no runtime.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OwnedClass_FindsNoOwnerForNoObject()
    {
        var owned = new ObjectiveCOwnedClass(new(Implementation), new(0));

        using (Assert.Multiple())
        {
            await Assert.That(owned.Holds(ObjectiveCObject.None, default)).IsFalse();
            await Assert.That(owned.OwnerOf(ObjectiveCObject.None, default)).IsNull();
        }
    }
}
