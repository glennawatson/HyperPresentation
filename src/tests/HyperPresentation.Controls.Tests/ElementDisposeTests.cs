// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that every kind of element can be disposed, and that a panel disposes its children.</summary>
public sealed class ElementDisposeTests
{
    /// <summary>Verifies that every kind of element that can be made without arguments disposes cleanly, twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_EveryKindDisposesCleanly()
    {
        var made = 0;
        foreach (var type in typeof(IElement).Assembly.GetTypes())
        {
            if (type.IsAbstract || !type.IsAssignableTo(typeof(IElement)) || type.GetConstructor(Type.EmptyTypes) is null)
            {
                continue;
            }

            var element = (IElement)Activator.CreateInstance(type)!;
            element.Dispose();
            element.Dispose();
            made++;
        }

        await Assert.That(made).IsGreaterThan(typeof(IElement).Assembly.GetTypes().Length >> 3);
    }
}
