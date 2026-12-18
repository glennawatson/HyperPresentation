// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Platform;

namespace HyperPresentation.Core.Tests;

/// <summary>Checks which app ids may name a folder.</summary>
public sealed class AppFoldersTests
{
    /// <summary>Verifies an id that is blank, a parent folder or a path is refused.</summary>
    /// <param name="applicationId">The id.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments(" ")]
    [Arguments(".")]
    [Arguments("..")]
    [Arguments("a/b")]
    [Arguments("a\\b")]
    public async Task Id_ThatCannotNameAFolder_IsRefused(string applicationId) =>
        await Assert.That(() => AppFolders.ThrowIfNotFolderName(applicationId)).Throws<ArgumentException>();

    /// <summary>Verifies an ordinary id is taken.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OrdinaryId_IsTaken() => await Assert.That(static () => AppFolders.ThrowIfNotFolderName("net.example.app")).ThrowsNothing();
}
