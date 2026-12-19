// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.DBus;

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>Answers the methods and properties of <c>org.a11y.atspi.Action</c>: what an element does when it is activated.</summary>
public static class AtSpiActionMethods
{
    /// <summary>Gets the methods by name.</summary>
    public static Dictionary<string, AtSpiMethod> Methods { get; } = new(StringComparer.Ordinal)
    {
        ["GetActions"] = static (in AtSpiCall call, ref DBusMessageReader reader) => ReplyActions(call),
        ["DoAction"] = static (in AtSpiCall call, ref DBusMessageReader reader) => call.ReplyBool(call.Session.Tree.DoAction(call.Node.Id, reader.ReadInt32())),
        ["GetName"] = static (in AtSpiCall call, ref DBusMessageReader reader) => ReplyName(call, reader.ReadInt32()),
        ["GetDescription"] = static (in AtSpiCall call, ref DBusMessageReader reader) => ReplyName(call, reader.ReadInt32()),
        ["GetLocalizedName"] = static (in AtSpiCall call, ref DBusMessageReader reader) => ReplyName(call, reader.ReadInt32()),
        ["GetKeyBinding"] = static (in AtSpiCall call, ref DBusMessageReader reader) => call.ReplyString(KeyBindingOf(call.Node, reader.ReadInt32())),
    };

    /// <summary>Gets the properties by name.</summary>
    public static Dictionary<string, AtSpiProperty> Properties { get; } = new(StringComparer.Ordinal)
    {
        ["NActions"] = static (in AtSpiCall call, ref DBusMessageWriter writer) => writer.WriteVariantInt32(call.Node.Actions.Length),
    };

    /// <summary>
    /// Gets the keys of an action, as AT-SPI writes them: the access key, every key on the way and the shortcut, with a semicolon between.
    /// The keys of an element use its first action.
    /// </summary>
    /// <param name="node">The element.</param>
    /// <param name="index">The action's index.</param>
    /// <returns>The keys, or empty for none.</returns>
    private static string KeyBindingOf(AccessibleNode node, int index) =>
        index != 0 || node.Keys.IsEmpty ? string.Empty : $"{node.Keys.Mnemonic};{node.Keys.Sequence};{node.Keys.Shortcut}";

    /// <summary>Replies with the name of an action.</summary>
    /// <param name="call">The request.</param>
    /// <param name="index">The action's index.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ReplyName(in AtSpiCall call, int index) =>
        call.ReplyString(index >= 0 && index < call.Node.Actions.Length ? call.Node.Actions[index] : string.Empty);

    /// <summary>Replies with every action as a name, a description and a key binding.</summary>
    /// <param name="call">The request.</param>
    private static void ReplyActions(in AtSpiCall call)
    {
        using var writer = call.Request.CreateReplyWriter("a(sss)");
        var start = writer.WriteArrayStart(DBusProtocol.StructAlignment);
        for (var index = 0; index < call.Node.Actions.Length; index++)
        {
            var action = call.Node.Actions[index];
            writer.WriteStructureStart();
            writer.WriteString(action);
            writer.WriteString(action);
            writer.WriteString(KeyBindingOf(call.Node, index));
        }

        writer.WriteArrayEnd(start);
        call.Request.Reply(writer.CreateMessage());
    }
}
