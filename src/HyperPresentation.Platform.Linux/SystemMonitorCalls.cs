// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Platform.Linux;

/// <summary>Makes the calls that follow the desktop's settings, sleep and session.</summary>
internal static class SystemMonitorCalls
{
    /// <summary>The power profile monitor portal.</summary>
    private const string PowerInterface = "org.freedesktop.portal.PowerProfileMonitor";

    /// <summary>The inhibit flag that refuses a log out.</summary>
    private const uint InhibitLogOut = 1;

    /// <summary>Runs a step that a desktop may not offer.</summary>
    /// <param name="step">The step.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>A task that ends when it is done.</returns>
    internal static async Task TryAsync(Func<CancellationToken, Task> step, CancellationToken cancellationToken)
    {
        try
        {
            await step(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is DBusErrorException or InvalidDataException)
        {
            // The desktop does not offer this part, so the preference stays unknown.
        }
    }

    /// <summary>Makes the call that reads every setting.</summary>
    /// <returns>The call.</returns>
    internal static DBusOutgoingMessage ReadAllCall()
    {
        using var writer = DBusMessageWriter.MethodCall(LinuxSystemMonitor.PortalName, LinuxSystemMonitor.PortalPath, LinuxSystemMonitor.SettingsInterface, "ReadAll", "as");
        writer.WriteStringArray([LinuxSettingsReader.Appearance, LinuxSettingsReader.Interface]);
        return writer.CreateMessage();
    }

    /// <summary>Makes the call that reads whether the power saver is on.</summary>
    /// <returns>The call.</returns>
    internal static DBusOutgoingMessage PowerSavingCall()
    {
        using var writer = DBusMessageWriter.MethodCall(LinuxSystemMonitor.PortalName, LinuxSystemMonitor.PortalPath, LinuxSystemMonitor.PropertiesInterface, "Get", "ss");
        writer.WriteString(PowerInterface);
        writer.WriteString("power-saver-enabled");
        return writer.CreateMessage();
    }

    /// <summary>Makes the call that asks to be told of the session's state.</summary>
    /// <returns>The call.</returns>
    internal static DBusOutgoingMessage CreateMonitorCall()
    {
        using var writer = DBusMessageWriter.MethodCall(LinuxSystemMonitor.PortalName, LinuxSystemMonitor.PortalPath, LinuxSystemMonitor.InhibitInterface, "CreateMonitor", "sa{sv}");
        writer.WriteString(string.Empty);
        var options = writer.WriteDictionaryStart();
        writer.WriteDictionaryEntryStart();
        writer.WriteString("handle_token");
        writer.WriteVariantString("hyperpresentation_monitor");
        writer.WriteDictionaryEntryStart();
        writer.WriteString("session_handle_token");
        writer.WriteVariantString("hyperpresentation_session");
        writer.WriteDictionaryEnd(options);
        return writer.CreateMessage();
    }

    /// <summary>Makes the call that refuses a log out.</summary>
    /// <returns>The call.</returns>
    internal static DBusOutgoingMessage InhibitCall()
    {
        using var writer = DBusMessageWriter.MethodCall(LinuxSystemMonitor.PortalName, LinuxSystemMonitor.PortalPath, LinuxSystemMonitor.InhibitInterface, "Inhibit", "sua{sv}");
        writer.WriteString(string.Empty);
        writer.WriteUInt32(InhibitLogOut);
        var options = writer.WriteDictionaryStart();
        writer.WriteDictionaryEntryStart();
        writer.WriteString("handle_token");
        writer.WriteVariantString(LinuxSystemMonitor.InhibitToken);
        writer.WriteDictionaryEntryStart();
        writer.WriteString("reason");
        writer.WriteVariantString("There is work that is not saved.");
        writer.WriteDictionaryEnd(options);
        return writer.CreateMessage();
    }

    /// <summary>Makes the call that says this app has had its say.</summary>
    /// <param name="session">The monitor session's path.</param>
    /// <returns>The call.</returns>
    internal static DBusOutgoingMessage QueryEndResponseCall(string session)
    {
        using var writer = DBusMessageWriter.MethodCall(LinuxSystemMonitor.PortalName, LinuxSystemMonitor.PortalPath, LinuxSystemMonitor.InhibitInterface, "QueryEndResponse", "o");
        writer.WriteObjectPath(session);
        return writer.CreateMessage();
    }

    /// <summary>Makes the call that lifts a refusal.</summary>
    /// <param name="request">The request's path.</param>
    /// <returns>The call.</returns>
    internal static DBusOutgoingMessage CloseRequestCall(string request)
    {
        using var writer = DBusMessageWriter.MethodCall(LinuxSystemMonitor.PortalName, request, "org.freedesktop.portal.Request", "Close", null);
        return writer.CreateMessage();
    }
}
