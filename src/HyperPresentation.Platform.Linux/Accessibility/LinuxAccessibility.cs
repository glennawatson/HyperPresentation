// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Platform.Linux.Accessibility;

/// <summary>
/// The Linux side of screen reader access: tells whether a screen reader or other assistive technology is switched on, and serves
/// the app's elements to it over AT-SPI2. It does not depend on X11 or Wayland.
/// </summary>
public static class LinuxAccessibility
{
    /// <summary>Checks whether assistive technologies are switched on for this session.</summary>
    /// <returns>A cold signal giving once whether a screen reader or another assistive technology is enabled; <see langword="false"/> when the session has no accessibility service.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<bool> IsAssistiveTechnologyEnabled() => IsAssistiveTechnologyEnabled(NullLogger.Instance);

    /// <summary>Checks whether assistive technologies are switched on for this session, reporting a switch that cannot be read.</summary>
    /// <param name="logger">The logger a switch that cannot be read is reported to.</param>
    /// <returns>A cold signal giving once whether a screen reader or another assistive technology is enabled; <see langword="false"/> when the session has no accessibility service.</returns>
    public static IObservable<bool> IsAssistiveTechnologyEnabled(ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        return new SwitchMapSignal<DBusConnection?, bool>(
            SessionBus.TryConnect(),
            session => session is null
                ? ImmutableReturnFalseSignal.Instance

                // The connection lives as long as the two reads; the first switch that is on ends the check.
                : new UseSignal<DBusConnection, bool>(
                    () => session,
                    open => new SwitchMapSignal<bool, bool>(
                        ReadFlag(open, AtSpiNames.IsEnabledProperty, logger),
                        enabled => enabled ? ImmutableReturnTrueSignal.Instance : ReadFlag(open, AtSpiNames.ScreenReaderEnabledProperty, logger))));
    }

    /// <summary>Starts serving the app's elements to screen readers.</summary>
    /// <param name="tree">The elements to serve.</param>
    /// <returns>A cold signal giving the running server, to dispose when the app no longer serves elements, or <see langword="null"/> when there is no accessibility bus.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<IDisposable?> Start(IAccessibleTree tree) => Start(tree, NullLogger.Instance);

    /// <summary>Starts serving the app's elements to screen readers, reporting problems to a logger.</summary>
    /// <param name="tree">The elements to serve.</param>
    /// <param name="logger">The logger problems are reported to.</param>
    /// <returns>A cold signal giving the running server, to dispose when the app no longer serves elements, or <see langword="null"/> when there is no accessibility bus.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<IDisposable?> Start(IAccessibleTree tree, ILogger logger) =>
        new FusedMapSignal<AtSpiServer?, IDisposable?>(AtSpiServer.TryStart(tree, logger), static server => server);

    /// <summary>Reads one of the accessibility service's switches.</summary>
    /// <param name="session">The session bus.</param>
    /// <param name="property">The switch.</param>
    /// <param name="logger">The logger a switch that cannot be read is reported to.</param>
    /// <returns>A cold signal giving once whether it is on.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static RecoverSignal<bool, DBusErrorException> ReadFlag(DBusConnection session, string property, ILogger logger) =>
        new(
            new FromAsyncSignal<bool>(token => session.CallAsync(GetFlagCall(property), static reply => reply.GetBodyReader().ReadVariantBool(), token)),
            ex =>
            {
                LogMessages.CarriedOn(logger, ex, $"Could not read {property}.");
                return ImmutableReturnFalseSignal.Instance;
            });

    /// <summary>Writes the call that reads one of the accessibility service's switches.</summary>
    /// <param name="property">The switch.</param>
    /// <returns>The call.</returns>
    private static DBusOutgoingMessage GetFlagCall(string property)
    {
        using var writer = DBusMessageWriter.MethodCall(AtSpiNames.BusService, AtSpiNames.BusPath, AtSpiNames.PropertiesInterface, "Get", "ss");
        writer.WriteString(AtSpiNames.StatusInterface);
        writer.WriteString(property);
        return writer.CreateMessage();
    }
}
