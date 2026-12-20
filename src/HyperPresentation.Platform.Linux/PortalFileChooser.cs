// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Runtime.CompilerServices;
using System.Text;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Platform.Linux;

/// <summary>Opens the desktop file chooser through the session bus.</summary>
public static class PortalFileChooser
{
    /// <summary>The service that selects the file chooser for the current desktop.</summary>
    private const string Desktop = "org.freedesktop.portal.Desktop";

    /// <summary>The portal's object path.</summary>
    private const string DesktopPath = "/org/freedesktop/portal/desktop";

    /// <summary>The start of the path of a request, before the sender and the token.</summary>
    private const string RequestPrefix = "/org/freedesktop/portal/desktop/request/";

    /// <summary>The interface of the chooser.</summary>
    private const string FileChooserInterface = "org.freedesktop.portal.FileChooser";

    /// <summary>The interface of a request, which signals the user's choice.</summary>
    private const string RequestInterface = "org.freedesktop.portal.Request";

    /// <summary>The signal that carries the user's choice.</summary>
    private const string ResponseSignal = "Response";

    /// <summary>The option of the response that holds the chosen files.</summary>
    private const string UrisOption = "uris";

    /// <summary>The signature of a variant that holds strings.</summary>
    private const string StringsVariant = "as";

    /// <summary>The kind of pattern the portal reads as a glob, such as <c>*.pdf</c>.</summary>
    private const uint GlobPattern = 0;

    /// <summary>Requests a selection on a dedicated connection, which owns the portal request.</summary>
    /// <param name="request">The selection requested.</param>
    /// <param name="parent">The exported window identifier.</param>
    /// <returns>The paths selected, or null when there is no session bus.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<string[]>? Pick(FilePickerRequest request, string parent) => Pick(request, parent, DBusAddress.Session());

    /// <summary>Requests a selection through the session bus at an address.</summary>
    /// <param name="request">The selection requested.</param>
    /// <param name="parent">The exported window identifier.</param>
    /// <param name="address">The session bus address, or <see langword="null"/> or empty when there is no session bus.</param>
    /// <returns>The paths selected, or null when there is no session bus.</returns>
    public static IObservable<string[]>? Pick(FilePickerRequest request, string parent, string? address) =>
        string.IsNullOrEmpty(address)
            ? null
            : new RecoverSignal<string[], DBusErrorException>(
                new FromAsyncSignal<string[]>(token => ChooseAsync(address, parent, request, token)),
                static error => new ImmediateThrowSignal<string[]>(new IOException("The desktop file chooser is unavailable.", error)));

    /// <summary>Reads the local paths from a chooser's response: none when the user cancelled or the response names no files.</summary>
    /// <param name="response">The response signal.</param>
    /// <returns>The paths.</returns>
    public static string[] ReadPaths(DBusMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);
        var reader = response.GetBodyReader();
        if (reader.ReadUInt32() != 0)
        {
            return [];
        }

        var end = reader.ReadDictionaryStart();
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            var key = reader.ReadString();
            var type = reader.ReadSignature();
            if (key == UrisOption && type == StringsVariant)
            {
                return ReadLocalPaths(ref reader);
            }

            reader.SkipValue(type);
        }

        return [];
    }

    /// <summary>Subscribes before opening the chooser so a quick reply reaches the caller.</summary>
    /// <param name="address">The session bus.</param>
    /// <param name="parent">The exported window identifier.</param>
    /// <param name="request">The selection requested.</param>
    /// <param name="cancellationToken">Stops waiting for the user.</param>
    /// <returns>The paths selected.</returns>
    private static async Task<string[]> ChooseAsync(string address, string parent, FilePickerRequest request, CancellationToken cancellationToken)
    {
        using var bus = new DBusConnection(address);
        await bus.ConnectAsync(cancellationToken).ConfigureAwait(false);
        var id = $"hyperpresentation_{Guid.NewGuid():N}";
        ArgumentNullException.ThrowIfNull(bus.UniqueName);
        var sender = bus.UniqueName.TrimStart(':').Replace('.', '_');
        var rule = new DBusMatchRule(Desktop, $"{RequestPrefix}{sender}/{id}", RequestInterface, ResponseSignal);
        var answer = new TaskCompletionSource<string[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = await bus.SubscribeAsync(
            rule,
            response => _ = answer.TrySetResult(ReadPaths(response)),
            reason => _ = answer.TrySetException(new IOException("The desktop file chooser disconnected.", reason)),
            cancellationToken).ConfigureAwait(false);
        using var opened = await bus.CallAsync(Open(parent, request, id), cancellationToken).ConfigureAwait(false);
        return await answer.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Writes the open or save call with the reader's starting folder.</summary>
    /// <param name="parent">The exported window identifier.</param>
    /// <param name="request">The selection requested.</param>
    /// <param name="id">The token that names the request.</param>
    /// <returns>The call.</returns>
    private static DBusOutgoingMessage Open(string parent, FilePickerRequest request, string id)
    {
        var writer = DBusMessageWriter.MethodCall(Desktop, DesktopPath, FileChooserInterface, request.SaveName is null ? "OpenFile" : "SaveFile", "ssa{sv}");
        try
        {
            writer.WriteString(parent);
            writer.WriteString(request.Title);
            var options = writer.WriteDictionaryStart();
            WriteStringOption(ref writer, "handle_token", id);
            WriteFolderOption(ref writer, request.Folder);
            if (request.SaveName is { } name)
            {
                WriteStringOption(ref writer, "current_name", name);
            }
            else
            {
                WriteBoolOption(ref writer, "directory", request.Directories);
                WriteBoolOption(ref writer, "multiple", request.Multiple);
            }

            WriteFilters(ref writer, request.Filters);
            writer.WriteDictionaryEnd(options);
            return writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Writes an option that holds a string.</summary>
    /// <param name="writer">The writer, inside the options.</param>
    /// <param name="option">The option's name.</param>
    /// <param name="value">Its value.</param>
    private static void WriteStringOption(ref DBusMessageWriter writer, string option, string value)
    {
        writer.WriteDictionaryEntryStart();
        writer.WriteString(option);
        writer.WriteVariantString(value);
    }

    /// <summary>Writes an option that holds a boolean.</summary>
    /// <param name="writer">The writer, inside the options.</param>
    /// <param name="option">The option's name.</param>
    /// <param name="value">Its value.</param>
    private static void WriteBoolOption(ref DBusMessageWriter writer, string option, bool value)
    {
        writer.WriteDictionaryEntryStart();
        writer.WriteString(option);
        writer.WriteVariantBool(value);
    }

    /// <summary>Writes the folder the chooser starts in, which the portal takes as the path's bytes with a terminating zero.</summary>
    /// <param name="writer">The writer, inside the options.</param>
    /// <param name="folder">The folder.</param>
    private static void WriteFolderOption(ref DBusMessageWriter writer, string folder)
    {
        var bytes = ArrayPool<byte>.Shared.Rent(Encoding.UTF8.GetByteCount(folder) + 1);
        try
        {
            var length = Encoding.UTF8.GetBytes(folder, bytes);
            bytes[length] = 0;
            writer.WriteDictionaryEntryStart();
            writer.WriteString("current_folder");
            writer.WriteVariantBytes(bytes.AsSpan(0, length + 1));
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(bytes);
        }
    }

    /// <summary>Writes the chooser's kinds of file as the portal's "filters" option: an array of a name and its glob patterns, a(sa(us)).</summary>
    /// <param name="writer">The writer, inside the options.</param>
    /// <param name="filters">The kinds of file.</param>
    private static void WriteFilters(ref DBusMessageWriter writer, IReadOnlyList<FileFilter> filters)
    {
        if (filters.Count == 0)
        {
            return;
        }

        writer.WriteDictionaryEntryStart();
        writer.WriteString("filters");
        writer.WriteSignature("a(sa(us))");
        var all = writer.WriteArrayStart(DBusProtocol.StructAlignment);
        foreach (var filter in filters)
        {
            writer.WriteStructureStart();
            writer.WriteString(filter.Name);
            var patterns = writer.WriteArrayStart(DBusProtocol.StructAlignment);
            foreach (var pattern in filter.Patterns)
            {
                writer.WriteStructureStart();
                writer.WriteUInt32(GlobPattern);
                writer.WriteString(pattern);
            }

            writer.WriteArrayEnd(patterns);
        }

        writer.WriteArrayEnd(all);
    }

    /// <summary>Reads the files of the response as local paths, passing over any that are not local files.</summary>
    /// <param name="reader">The reader, on the array of URIs.</param>
    /// <returns>The paths.</returns>
    private static string[] ReadLocalPaths(ref DBusMessageReader reader)
    {
        var paths = new List<string>();
        var end = reader.ReadArrayStart(DBusProtocol.IntAlignment);
        while (reader.HasNext(end))
        {
            if (Uri.TryCreate(reader.ReadString(), UriKind.Absolute, out var uri) && uri.IsFile)
            {
                paths.Add(uri.LocalPath);
            }
        }

        return [.. paths];
    }
}
