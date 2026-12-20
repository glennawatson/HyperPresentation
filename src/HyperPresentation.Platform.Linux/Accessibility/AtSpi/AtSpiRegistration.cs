// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Platform.Linux.DBus;
using Microsoft.Extensions.Logging;
using ReactiveUI.Primitives.Advanced;
using ReactiveUI.Primitives.Concurrency;

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>Finds the accessibility bus and tells it of the app.</summary>
internal static class AtSpiRegistration
{
    /// <summary>How long the registry may take to accept the application.</summary>
    private static readonly TimeSpan EmbedTimeout = TimeSpan.FromSeconds(5);

    /// <summary>How often attaching to the registry is tried again while the registry is not there.</summary>
    private static readonly TimeSpan EmbedRetryPeriod = TimeSpan.FromSeconds(3);

    /// <summary>Makes an attempt, then a wait, for as long as the sequence is read.</summary>
    /// <param name="bus">The connection to the accessibility bus.</param>
    /// <param name="session">The server's state, which takes the desktop, or <see langword="null"/> to drop it.</param>
    /// <param name="logger">The logger a refused attempt is reported to.</param>
    /// <returns>The attempts and the waits between them.</returns>
    internal static IEnumerable<IObservable<bool>> AttemptsForever(DBusConnection bus, AtSpiSession? session, ILogger logger)
    {
        while (true)
        {
            yield return TryEmbed(bus, session, logger);
            yield return new FusedMapSignal<long, bool>(new AfterSignal(EmbedRetryPeriod, TaskPoolSequencer.Default), static _ => false);
        }
    }

    /// <summary>Asks the session bus for the address of the accessibility bus.</summary>
    /// <param name="logger">The logger problems are reported to.</param>
    /// <returns>A cold signal giving once the address, or <see langword="null"/> when the session has no accessibility bus.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<string?> GetBusAddress(ILogger logger) =>
        new SwitchMapSignal<DBusConnection?, string?>(
            SessionBus.TryConnect(),
            session => session is null
                ? new ImmediateReturnSignal<string?>(null)
                : new UseSignal<DBusConnection, string?>(() => session, open => ReadBusAddress(open, logger)));

    /// <summary>Records that the registry did not accept the application yet.</summary>
    /// <param name="exception">The failure.</param>
    /// <param name="logger">The logger the failure is reported to.</param>
    /// <returns>A signal giving <see langword="false"/>.</returns>
    internal static IObservable<bool> NotAcceptedYet(Exception exception, ILogger logger)
    {
        LogMessages.CarriedOn(logger, exception, "The AT-SPI registry did not accept the application yet.");
        return ImmutableReturnFalseSignal.Instance;
    }

    /// <summary>Reads the accessibility bus address from the session bus.</summary>
    /// <param name="session">The open session bus.</param>
    /// <param name="logger">The logger problems are reported to.</param>
    /// <returns>A cold signal giving once the address, or <see langword="null"/> when the session has no accessibility bus.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static RecoverSignal<string?, DBusErrorException> ReadBusAddress(DBusConnection session, ILogger logger) =>
        new(
            new FromAsyncSignal<string?>(async token => await session.CallAsync(GetAddressCall(), static reply => reply.GetBodyReader().ReadString(), token).ConfigureAwait(false)),
            ex =>
            {
                LogMessages.CarriedOn(logger, ex, "The session has no accessibility bus.");
                return new ImmediateReturnSignal<string?>(null);
            });

    /// <summary>Writes the call that asks the session bus's accessibility service for the accessibility bus's address.</summary>
    /// <returns>The call.</returns>
    private static DBusOutgoingMessage GetAddressCall()
    {
        using var writer = DBusMessageWriter.MethodCall(AtSpiNames.BusService, AtSpiNames.BusPath, AtSpiNames.BusInterface, AtSpiNames.GetAddressMethod, null);
        return writer.CreateMessage();
    }

    /// <summary>Writes the call that attaches the application to the registry.</summary>
    /// <param name="busName">The application's unique name on the accessibility bus.</param>
    /// <returns>The call.</returns>
    private static DBusOutgoingMessage EmbedCall(string busName)
    {
        using var writer = DBusMessageWriter.MethodCall(AtSpiNames.RegistryService, AtSpiNames.RootPath, AtSpiNames.SocketInterface, AtSpiNames.EmbedMethod, "(so)");
        writer.WriteStructureStart();
        writer.WriteString(busName);
        writer.WriteObjectPath(AtSpiNames.RootPath);
        return writer.CreateMessage();
    }

    /// <summary>Makes one attempt to attach to the registry, which is what makes screen readers see the application.</summary>
    /// <param name="bus">The connection to the accessibility bus.</param>
    /// <param name="session">The server's state, which takes the desktop, or <see langword="null"/> to drop it.</param>
    /// <param name="logger">The logger a refused attempt is reported to.</param>
    /// <returns>A cold signal giving once whether the registry accepted the application.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IObservable<bool> TryEmbed(DBusConnection bus, AtSpiSession? session, ILogger logger) =>
        AtSpiServer.CarryOnRefused(
            new ExpireSignal<bool>(
                new FromAsyncSignal<bool>(async token =>
                {
                    // Unsubscribing, as the timeout does, cancels the token, which forgets the call so a late answer is dropped.
                    ArgumentNullException.ThrowIfNull(bus.UniqueName);
                    using var reply = await bus.CallAsync(EmbedCall(bus.UniqueName), token).ConfigureAwait(false);
                    session?.SitOn(ReadDesktop(reply));
                    return true;
                }),
                EmbedTimeout),
            logger);

    /// <summary>Reads the desktop object the registry answers an attach with.</summary>
    /// <param name="reply">The registry's answer.</param>
    /// <returns>The desktop, or <see langword="null"/> when the answer names none.</returns>
    private static AtSpiReference? ReadDesktop(DBusMessage reply)
    {
        var reader = reply.GetBodyReader();
        reader.AlignStruct();
        var name = reader.ReadString();
        var path = reader.ReadObjectPath();
        return name.Length > 0 ? new(name, path) : null;
    }
}
