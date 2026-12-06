// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using Tmds.DBus.Protocol;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>A private bus with the AT-SPI request handler and the event emitter on one connection and a screen reader stand-in on another.</summary>
[DebuggerDisplay("AtSpiHandlerHarness: {ServerName}")]
internal sealed class AtSpiHandlerHarness : IAsyncDisposable
{
    /// <summary>The method of the standard properties interface that reads one property.</summary>
    private const string GetMethod = "Get";

    /// <summary>The signature of two strings.</summary>
    private const string TwoStringsSignature = "ss";

    /// <summary>The private bus.</summary>
    private readonly PrivateBus _bus;

    /// <summary>The connection the handler is on.</summary>
    private readonly DBusConnection _server;

    /// <summary>The connection that makes the calls.</summary>
    private readonly DBusConnection _client;

    /// <summary>The signals the stand-in screen reader has heard.</summary>
    private AtSpiSignalListener? _listener;

    /// <summary>Initializes a new instance of the <see cref="AtSpiHandlerHarness"/> class.</summary>
    /// <param name="bus">The private bus.</param>
    /// <param name="server">The connection the handler is on.</param>
    /// <param name="client">The connection that makes the calls.</param>
    /// <param name="tree">The tree served.</param>
    private AtSpiHandlerHarness(PrivateBus bus, DBusConnection server, DBusConnection client, ScriptedAccessibleTree tree)
    {
        _bus = bus;
        _server = server;
        _client = client;
        Tree = tree;
        Session = new(tree, server.UniqueName ?? string.Empty);
        Emitter = new(server, Session);
    }

    /// <summary>Gets the tree served.</summary>
    internal ScriptedAccessibleTree Tree { get; }

    /// <summary>Gets the server's state.</summary>
    internal AtSpiSession Session { get; }

    /// <summary>Gets the emitter that sends events from the server's connection.</summary>
    internal AtSpiEmitter Emitter { get; }

    /// <summary>Gets the unique name of the connection the handler is on.</summary>
    internal string ServerName => _server.UniqueName ?? string.Empty;

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        _server.Dispose();
        await _bus.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>Starts a bus with the handler on it, or skips the test when no D-Bus daemon is installed.</summary>
    /// <param name="tree">The tree to serve.</param>
    /// <returns>The harness.</returns>
    internal static async Task<AtSpiHandlerHarness> StartAsync(ScriptedAccessibleTree tree)
    {
        var bus = await PrivateBus.TryStartAsync().ConfigureAwait(false);
        if (bus is null)
        {
            Skip.Test("dbus-daemon is not installed.");
        }

        var server = await bus!.ConnectAsync().ConfigureAwait(false);
        var client = await bus.ConnectAsync().ConfigureAwait(false);
        var harness = new AtSpiHandlerHarness(bus, server, client, tree);
        server.AddMethodHandler(new AtSpiObjectHandler(harness.Session));
        var rule = new MatchRule { Type = MessageType.Signal, Sender = harness.ServerName };
        harness._listener = await AtSpiSignalListener.StartAsync(client, rule).ConfigureAwait(false);
        return harness;
    }

    /// <summary>Calls a method on the handler.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="path">The object path.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="member">The method.</param>
    /// <param name="signature">The signature of the arguments, or <see langword="null"/> for none.</param>
    /// <param name="arguments">Writes the arguments, or <see langword="null"/> for none.</param>
    /// <param name="reader">Reads the result.</param>
    /// <returns>The result.</returns>
    internal async Task<T> CallAsync<T>(string path, string interfaceName, string member, string? signature, WriteCallArguments? arguments, MessageValueReader<T> reader)
    {
        var writer = _client.GetMessageWriter();
        MessageBuffer message;
        try
        {
            writer.WriteMethodCallHeader(ServerName, path, interfaceName, member, signature);
            arguments?.Invoke(ref writer);
            message = writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }

        return await _client.CallMethodAsync(message, reader).ConfigureAwait(false);
    }

    /// <summary>Calls a method that takes no arguments.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="path">The object path.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="member">The method.</param>
    /// <param name="reader">Reads the result.</param>
    /// <returns>The result.</returns>
    internal Task<T> CallAsync<T>(string path, string interfaceName, string member, MessageValueReader<T> reader) =>
        CallAsync(path, interfaceName, member, null, null, reader);

    /// <summary>Turns a change of the tree into event signals, the way the server does.</summary>
    /// <param name="change">The change.</param>
    internal void Apply(AccessibleChange change) => AtSpiChanges.Apply(change, Tree, Emitter);

    /// <summary>Reads a string property through the standard properties interface.</summary>
    /// <param name="path">The object path.</param>
    /// <param name="interfaceName">The interface the property is on.</param>
    /// <param name="name">The property.</param>
    /// <returns>The value.</returns>
    internal Task<string> GetStringPropertyAsync(string path, string interfaceName, string name) =>
        CallAsync(
            path,
            AtSpiNames.PropertiesInterface,
            GetMethod,
            TwoStringsSignature,
            (ref MessageWriter writer) => WriteTwoStrings(ref writer, interfaceName, name),
            static (message, _) => message.GetBodyReader().ReadVariantValue().GetString());

    /// <summary>Reads a 32 bit property through the standard properties interface.</summary>
    /// <param name="path">The object path.</param>
    /// <param name="interfaceName">The interface the property is on.</param>
    /// <param name="name">The property.</param>
    /// <returns>The value.</returns>
    internal Task<int> GetIntPropertyAsync(string path, string interfaceName, string name) =>
        CallAsync(
            path,
            AtSpiNames.PropertiesInterface,
            GetMethod,
            TwoStringsSignature,
            (ref MessageWriter writer) => WriteTwoStrings(ref writer, interfaceName, name),
            static (message, _) => message.GetBodyReader().ReadVariantValue().GetInt32());

    /// <summary>Waits for a signal of a name.</summary>
    /// <param name="member">The signal's name.</param>
    /// <returns>The first signal of that name that arrives.</returns>
    internal Task<AtSpiSignal> NextSignalAsync(string member) => _listener!.NextAsync(member);

    /// <summary>Collects the signals that arrive before a marker signal.</summary>
    /// <param name="marker">The name of the marker signal, which the test sends last.</param>
    /// <returns>The signals before the marker, oldest first.</returns>
    internal Task<List<AtSpiSignal>> CollectUntilAsync(string marker) => _listener!.CollectUntilAsync(marker);

    /// <summary>Writes two strings.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="first">The first string.</param>
    /// <param name="second">The second string.</param>
    private static void WriteTwoStrings(ref MessageWriter writer, string first, string second)
    {
        writer.WriteString(first);
        writer.WriteString(second);
    }
}
