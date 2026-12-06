// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the value behaviour of a file picker request: equality over every part, copying with a change, text and deconstruction.</summary>
public sealed class FilePickerRequestTests
{
    /// <summary>The folder of the requests the tests make.</summary>
    private const string Home = "/home";

    /// <summary>Verifies that a copy is equal and a change to any one part makes it different.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equality_CoversEveryPart()
    {
        var request = new FilePickerRequest(Home, "name.txt", false, false, "Save") { Filters = [new("Text", ["*.txt"])] };
        FilePickerRequest[] changed =
        [
            request with { Folder = "/tmp" },
            request with { SaveName = null },
            request with { Multiple = true },
            request with { Directories = true },
            request with { Title = "Other" },
            request with { Filters = [] },
        ];

        await Assert.That(request == (request with { })).IsTrue();
        await Assert.That(request.Equals((object)(request with { }))).IsTrue();
        await Assert.That(request.GetHashCode()).IsEqualTo((request with { }).GetHashCode());
        await Assert.That(Array.TrueForAll(changed, other => other != request && !other.Equals(request))).IsTrue();
        await Assert.That(request.Equals(new object())).IsFalse();
    }

    /// <summary>Verifies the text and the parts of a request.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToStringAndDeconstruct_ShowTheParts()
    {
        var request = new FilePickerRequest(Home, null, true, false, "Open");

        var (folder, saveName, multiple, directories, title) = request;

        await Assert.That(request.ToString()).Contains("Open");
        await Assert.That(folder).IsEqualTo(Home);
        await Assert.That(saveName).IsNull();
        await Assert.That(multiple).IsTrue();
        await Assert.That(directories).IsFalse();
        await Assert.That(title).IsEqualTo("Open");
        await Assert.That(request.Filters).IsEmpty();
    }
}
