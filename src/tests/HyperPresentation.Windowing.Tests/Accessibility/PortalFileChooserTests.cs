// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Windowing.Tests.DBus;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Opens the portal file chooser against a fake portal on a private bus.</summary>
/// <param name="fixture">The private bus shared by the tests of this class.</param>
[ClassDataSource<AccessibilityBusFixture>(Shared = SharedType.PerClass)]
[NotInParallel]
public sealed class PortalFileChooserTests(AccessibilityBusFixture fixture)
{
    /// <summary>The folder the chooser starts in.</summary>
    private const string Folder = "/home/user";

    /// <summary>The identifier of the parent window.</summary>
    private const string Parent = "x11:1f";

    /// <summary>The start of the answer's addresses.</summary>
    private const string FirstUri = "file:///tmp/a%20b.txt";

    /// <summary>A second file address.</summary>
    private const string SecondUri = "file:///tmp/c.txt";

    /// <summary>The path of the second file address.</summary>
    private const string SecondPath = "/tmp/c.txt";

    /// <summary>The number of files an answer with two file addresses gives.</summary>
    private const int TwoFiles = 2;

    /// <summary>How long a test lets the chooser run before it cancels, in milliseconds.</summary>
    private const int CancelAfterMilliseconds = 300;

    /// <summary>How long a test waits for the portal to be asked, in seconds.</summary>
    private const double WaitSeconds = 15;

    /// <summary>Verifies that the chosen files come back as paths, that other addresses are left out, and what the portal was asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pick_Open_ReturnsTheChosenPaths()
    {
        RequireBus();
        using var connection = await fixture.Bus!.ConnectAsync();
        var portal = await FakePortal.StartAsync(connection, new(PortalAnswerKind.Chosen, [FirstUri, "https://example.com/x", "not an address", SecondUri]));
        FilePickerRequest request = new(Folder, null, true, false, "Open a file");

        var paths = await PickerFor(request).ToTask();

        await Assert.That(paths).IsEquivalentTo(["/tmp/a b.txt", SecondPath]);
        await Assert.That(portal.Calls.Count).IsEqualTo(1);
        await Assert.That(portal.Calls[0].Method).IsEqualTo("OpenFile");
        await Assert.That(portal.Calls[0].Parent).IsEqualTo(Parent);
        await Assert.That(portal.Calls[0].Title).IsEqualTo("Open a file");
        await Assert.That(portal.Calls[0].Options["multiple"]).IsEqualTo(bool.TrueString);
        await Assert.That(portal.Calls[0].Options["directory"]).IsEqualTo(bool.FalseString);
        await Assert.That(portal.Calls[0].Options.ContainsKey("current_name")).IsFalse();
        await Assert.That(portal.Calls[0].Filters.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a save request names the file and asks for no multiple choice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pick_Save_NamesTheFile()
    {
        RequireBus();
        using var connection = await fixture.Bus!.ConnectAsync();
        var portal = await FakePortal.StartAsync(connection, new(PortalAnswerKind.Chosen, [SecondUri]));
        FilePickerRequest request = new(Folder, "report.pdf", false, false, "Save");

        var paths = await PickerFor(request).ToTask();

        await Assert.That(paths).IsEquivalentTo([SecondPath]);
        await Assert.That(portal.Calls[0].Method).IsEqualTo("SaveFile");
        await Assert.That(portal.Calls[0].Options["current_name"]).IsEqualTo("report.pdf");
        await Assert.That(portal.Calls[0].Options.ContainsKey("multiple")).IsFalse();
    }

    /// <summary>Verifies that the kinds of file reach the portal with their patterns.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pick_SendsTheKindsOfFile()
    {
        RequireBus();
        using var connection = await fixture.Bus!.ConnectAsync();
        var portal = await FakePortal.StartAsync(connection, new(PortalAnswerKind.Chosen, [SecondUri]));
        FilePickerRequest request = new(Folder, null, false, true, "Open") { Filters = [new("Documents", ["*.pdf", "*.txt"]), new("Everything", ["*"])] };

        _ = await PickerFor(request).ToTask();

        await Assert.That(portal.Calls[0].Filters.Count).IsEqualTo(TwoFiles);
        await Assert.That(portal.Calls[0].Filters[0].Name).IsEqualTo("Documents");
        await Assert.That(portal.Calls[0].Filters[0].Patterns).IsEquivalentTo(["*.pdf", "*.txt"]);
        await Assert.That(portal.Calls[0].Filters[1].Patterns).IsEquivalentTo(["*"]);
        await Assert.That(portal.Calls[0].Options["directory"]).IsEqualTo(bool.TrueString);
    }

    /// <summary>Verifies that closing the chooser, or finishing without files, gives no paths.</summary>
    /// <param name="kind">What the portal answers.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(PortalAnswerKind.Cancelled)]
    [Arguments(PortalAnswerKind.Empty)]
    public async Task Pick_WithoutAChoice_GivesNoPaths(PortalAnswerKind kind)
    {
        RequireBus();
        using var connection = await fixture.Bus!.ConnectAsync();
        _ = await FakePortal.StartAsync(connection, new(kind, []));
        FilePickerRequest request = new(Folder, null, false, false, "Open");

        var paths = await PickerFor(request).ToTask();

        await Assert.That(paths).IsEmpty();
    }

    /// <summary>Verifies that a session without the portal gives an error that says the chooser is unavailable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pick_WithoutAPortal_IsAnUnavailableError()
    {
        RequireBus();
        FilePickerRequest request = new(Folder, null, false, false, "Open");

        await Assert.That(async () => await PickerFor(request).ToTask()).Throws<IOException>();
    }

    /// <summary>Verifies that a session without a bus has no chooser.</summary>
    /// <param name="address">The session bus address.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    public async Task Pick_WithoutASessionBus_GivesNothing(string? address) =>
        await Assert.That(PortalFileChooser.Pick(new(Folder, null, false, false, "Open"), Parent, address)).IsNull();

    /// <summary>Verifies that a chooser whose bus goes away before it answers ends with an error.</summary>
    /// <param name="token">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pick_WhenTheBusGoesAway_IsAnError(CancellationToken token)
    {
        var bus = await PrivateBus.TryStartAsync();
        if (bus is null)
        {
            Skip.Test("dbus-daemon is not installed.");
            return;
        }

        await using (bus)
        {
            using var connection = await bus.ConnectAsync();
            var portal = await FakePortal.StartAsync(connection, new(PortalAnswerKind.Silent, []));
            var picking = PortalFileChooser.Pick(new(Folder, null, false, false, "Open"), Parent, bus.Address)!.ToTask(token);
            await Assert.That(() => portal.Calls.Count).WaitsFor(static count => count.IsEqualTo(1), TimeSpan.FromSeconds(WaitSeconds), cancellationToken: token);

            await bus.DisposeAsync();

            await Assert.That(async () => await picking).Throws<IOException>();
        }
    }

    /// <summary>Verifies that a chooser that stays open ends when the caller stops waiting.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pick_StopsWhenTheCallerCancels()
    {
        RequireBus();
        using var connection = await fixture.Bus!.ConnectAsync();
        _ = await FakePortal.StartAsync(connection, new(PortalAnswerKind.Silent, []));
        FilePickerRequest request = new(Folder, null, false, false, "Open");
        using var cancel = new CancellationTokenSource(CancelAfterMilliseconds);

        await Assert.That(async () => await PickerFor(request).ToTask(cancel.Token)).Throws<OperationCanceledException>();
    }

    /// <summary>
    /// Verifies that a response is read for its file addresses alone: other results, and addresses of a type that is not a list of
    /// strings, are passed over.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadPaths_PassesOverOtherResults()
    {
        var builder = new WireBuilder(false);
        builder.Header(DBusMessageType.Signal, DBusProtocol.NoReplyExpected, 1);
        builder.EndHeader();
        builder.UInt32(0);
        var results = builder.ArrayStart(DBusProtocol.StructAlignment);
        Result(builder, "choices", "u", static b => b.UInt32(1));
        Result(builder, "uris", "s", static b => b.String(FirstUri));
        Result(builder, "uris", "as", static b =>
        {
            var uris = b.ArrayStart(DBusProtocol.IntAlignment);
            b.String(SecondUri);
            b.ArrayEnd(uris);
        });
        builder.ArrayEnd(results);
        using var response = WireMessages.Read(builder.ToMessage());

        await Assert.That(PortalFileChooser.ReadPaths(response)).IsEquivalentTo([SecondPath]);
    }

    /// <summary>Verifies that with no session bus in the environment there is no chooser.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pick_NoSessionBusInTheEnvironment_GivesNothing()
    {
        using var scope = new SessionBusAddressScope(string.Empty);

        await Assert.That(PortalFileChooser.Pick(new(Folder, null, false, false, "Open"), Parent)).IsNull();
    }

    /// <summary>Writes one result of a response: its name, then its value as a variant.</summary>
    /// <param name="builder">The builder.</param>
    /// <param name="key">The result's name.</param>
    /// <param name="type">The value's signature.</param>
    /// <param name="value">Writes the value.</param>
    private static void Result(WireBuilder builder, string key, string type, Action<WireBuilder> value)
    {
        builder.Pad(DBusProtocol.StructAlignment);
        builder.String(key);
        builder.Signature(type);
        value(builder);
    }

    /// <summary>Starts a pick for a request.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The chooser's answer.</returns>
    private IObservable<string[]> PickerFor(FilePickerRequest request) => PortalFileChooser.Pick(request, Parent, fixture.Bus!.Address)!;

    /// <summary>Skips the test when there is no private bus.</summary>
    private void RequireBus()
    {
        if (fixture.Bus is null)
        {
            Skip.Test("dbus-daemon is not installed.");
        }
    }
}
